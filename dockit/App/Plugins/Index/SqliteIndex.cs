using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using DocKit.Plugins.Store;
using Microsoft.Data.Sqlite;

namespace DocKit.Plugins.Index;

public sealed record RefRow(string Src, string Field, string Dst, string? DstProp, string Kind);

// A cache of the JSON files in one SQLite file (store/.index.db). It can always be made again from the files.
//   docs        id, template, title, path, file time
//   t_<tpl>     one table for each template, one column for each property id; rollups are stored
//   refs        one row for each $link and each $ref (one shared table for all relations)
public sealed class SqliteIndex : IDisposable
{
    readonly FileStore store;
    readonly SqliteConnection db;

    public SqliteIndex(FileStore store)
    {
        this.store = store;
        db = new SqliteConnection($"Data Source={Path.Combine(store.Root, ".index.db")};Pooling=False");
        db.Open();
        Exec("""
            CREATE TABLE IF NOT EXISTS meta(key TEXT PRIMARY KEY, value TEXT);
            CREATE TABLE IF NOT EXISTS docs(id TEXT PRIMARY KEY, template TEXT NOT NULL, title TEXT NOT NULL, path TEXT NOT NULL, mtime INTEGER NOT NULL);
            CREATE INDEX IF NOT EXISTS docs_title ON docs(title COLLATE NOCASE);
            CREATE TABLE IF NOT EXISTS refs(src TEXT NOT NULL, field TEXT NOT NULL, dst TEXT NOT NULL, dst_prop TEXT, kind TEXT NOT NULL);
            CREATE INDEX IF NOT EXISTS refs_src ON refs(src);
            CREATE INDEX IF NOT EXISTS refs_dst ON refs(dst, field);
            """);
        if (IsStale()) Rebuild();
    }

    public void Dispose() => db.Dispose();

    public bool Rebuilt { get; private set; }

    // ---------- freshness: edits outside DocKit and template changes ----------

    string TemplatesHash()
    {
        var text = string.Join("\n", store.Templates.Values.OrderBy(t => t.Id).Select(t => System.Text.Json.JsonSerializer.Serialize(t, FileStore.Json)));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    }

    bool IsStale()
    {
        if (Scalar("SELECT value FROM meta WHERE key='templates'") as string != TemplatesHash()) return true;
        var known = Rows("SELECT path, mtime FROM docs", r => (r.GetString(0), r.GetInt64(1))).ToHashSet();
        var files = store.DocFiles().Select(f => (Path.GetFullPath(f), File.GetLastWriteTimeUtc(f).Ticks)).ToHashSet();
        return !known.SetEquals(files);
    }

    public int Rebuild()
    {
        using var tx = db.BeginTransaction();
        foreach (var t in Rows("SELECT name FROM sqlite_master WHERE type='table' AND name LIKE 't\\_%' ESCAPE '\\'", r => r.GetString(0), tx: tx))
            Exec($"DROP TABLE \"{t}\"", tx);
        Exec("DELETE FROM docs; DELETE FROM refs;", tx);
        foreach (var t in store.Templates.Values)
        {
            var cols = string.Concat(t.Props.Select(p => $", \"{p.Id}\" {SqlType(p)}"));
            Exec($"CREATE TABLE \"{Table(t.Id)}\"(id TEXT PRIMARY KEY, title TEXT NOT NULL{cols})", tx);
        }
        int n = 0;
        foreach (var f in store.DocFiles())
        {
            Write(JsonNode.Parse(File.ReadAllText(f))!.AsObject(), f, tx);
            n++;
        }
        foreach (var id in Rows("SELECT id FROM docs", r => r.GetString(0), tx: tx)) Rollups(id, tx);
        Exec("INSERT OR REPLACE INTO meta VALUES('templates', $h)", tx, ("$h", TemplatesHash()));
        tx.Commit();
        Rebuilt = true;
        return n;
    }

    // ---------- writes ----------

    public void Upsert(JsonObject doc, string path)
    {
        using var tx = db.BeginTransaction();
        var id = Doc.Id(doc);
        var before = LinkTargets(id, tx);
        Write(doc, path, tx);
        foreach (var parent in before.Union(LinkTargets(id, tx))) Rollups(parent, tx);
        Rollups(id, tx);
        tx.Commit();
    }

    void Write(JsonObject doc, string path, SqliteTransaction tx)
    {
        var id = Doc.Id(doc);
        var tpl = store.Template(Doc.Template(doc));
        Exec("INSERT OR REPLACE INTO docs VALUES($id, $t, $title, $p, $m)", tx,
            ("$id", id), ("$t", tpl.Id), ("$title", Doc.Title(doc)), ("$p", Path.GetFullPath(path)), ("$m", File.GetLastWriteTimeUtc(path).Ticks));

        var props = Doc.Props(doc);
        var cols = tpl.Props.Where(p => p.Type != "rollup").ToList();
        var names = string.Concat(cols.Select(p => $", \"{p.Id}\""));
        var vals = string.Concat(cols.Select((p, i) => $", $v{i}"));
        var args = new List<(string, object?)> { ("$id", id), ("$title", Doc.Title(doc)) };
        args.AddRange(cols.Select((p, i) => ($"$v{i}", Column(p, props[p.Id]))));
        Exec($"INSERT OR REPLACE INTO \"{Table(tpl.Id)}\"(id, title{names}) VALUES($id, $title{vals})", tx, [.. args]);

        Exec("DELETE FROM refs WHERE src=$id", tx, ("$id", id));
        foreach (var p in tpl.Props.Where(p => p.Type == "link"))
            if (props[p.Id]?["$link"] is JsonArray ids)
                foreach (var dst in ids)
                    Exec("INSERT INTO refs VALUES($s, $f, $d, NULL, 'link')", tx, ("$s", id), ("$f", "props." + p.Id), ("$d", dst!.GetValue<string>()));
        foreach (var (field, dst, prop) in RefsIn(doc, ""))
            Exec("INSERT INTO refs VALUES($s, $f, $d, $p, 'ref')", tx, ("$s", id), ("$f", field), ("$d", dst), ("$p", prop));
    }

    static IEnumerable<(string Field, string Dst, string Prop)> RefsIn(JsonNode? node, string at) => node switch
    {
        JsonObject r when r["$ref"] is not null => [(at.TrimStart('.'), r["$ref"]!.GetValue<string>(), r["prop"]!.GetValue<string>())],
        JsonObject o => o.Where(kv => kv.Key is not ("id" or "template" or "title" or "context"))
                         .SelectMany(kv => RefsIn(kv.Value, at + "." + kv.Key)),
        JsonArray a => a.SelectMany((x, i) => RefsIn(x, x is JsonObject { } xo && xo["$ref"] is not null ? at : $"{at}[{i}]")),
        _ => [],
    };

    // A rollup is stored in the parent row. It is calculated again when a linked document saves.
    void Rollups(string parent, SqliteTransaction tx)
    {
        var tplId = Scalar("SELECT template FROM docs WHERE id=$id", tx, ("$id", parent)) as string;
        if (tplId is null) return;
        foreach (var p in store.Template(tplId).Props.Where(p => p.Rollup is not null))
        {
            var r = p.Rollup!;
            var agg = r.Fn switch
            {
                "count" => "COUNT(*)",
                "sum" => $"COALESCE(SUM(c.\"{r.Prop}\"), 0)",
                _ => throw new Host.DocKitException($"Unknown rollup function '{r.Fn}'."),
            };
            var value = Scalar($"""
                SELECT {agg} FROM "{Table(r.Template)}" c
                JOIN refs l ON l.src = c.id AND l.kind = 'link' AND l.field = $f AND l.dst = $p
                """, tx, ("$f", "props." + r.Via), ("$p", parent));
            Exec($"UPDATE \"{Table(tplId)}\" SET \"{p.Id}\" = $v WHERE id = $id", tx, ("$v", value), ("$id", parent));
        }
    }

    List<string> LinkTargets(string id, SqliteTransaction tx) =>
        Rows("SELECT DISTINCT dst FROM refs WHERE src=$id AND kind='link'", r => r.GetString(0), ("$id", id), tx);

    // ---------- reads ----------

    public List<string> FindByTitle(string title) =>
        Rows("SELECT id FROM docs WHERE title=$t COLLATE NOCASE", r => r.GetString(0), ("$t", title));

    public string? Title(string id) => Scalar("SELECT title FROM docs WHERE id=$id", null, ("$id", id)) as string;

    public object? Stored(string id, string template, string propId) =>
        Scalar($"SELECT \"{propId}\" FROM \"{Table(template)}\" WHERE id=$id", null, ("$id", id));

    public List<RefRow> Refs(string id) =>
        Rows("SELECT src, field, dst, dst_prop, kind FROM refs WHERE src=$id ORDER BY field", Ref, ("$id", id));

    public List<RefRow> Backlinks(string id) =>
        Rows("SELECT src, field, dst, dst_prop, kind FROM refs WHERE dst=$id ORDER BY src, field", Ref, ("$id", id));

    // A view of one template: filters on typed columns, one sort column, the first rows.
    public List<Dictionary<string, object?>> View(string template, IEnumerable<(string Prop, string Op, string Value)> where, string? sort, bool desc, int limit)
    {
        var tpl = store.Template(template);
        var sql = new StringBuilder($"SELECT * FROM \"{Table(tpl.Id)}\" WHERE 1=1");
        var args = new List<(string, object?)>();
        int i = 0;
        foreach (var (prop, op, value) in where)
        {
            var col = prop == "title" ? "title" : tpl.Prop(prop)?.Id ?? throw new Host.DocKitException($"'{prop}' is not a property of '{tpl.Id}'.");
            if (op is not ("=" or "!=" or "<" or ">" or "<=" or ">=")) throw new Host.DocKitException($"Unknown operator '{op}'.");
            sql.Append($" AND \"{col}\" {op} $w{i}");
            args.Add(($"$w{i++}", double.TryParse(value, CultureInfo.InvariantCulture, out var d) ? d : value));
        }
        if (sort is not null)
        {
            var col = sort == "title" ? "title" : tpl.Prop(sort)?.Id ?? throw new Host.DocKitException($"'{sort}' is not a property of '{tpl.Id}'.");
            sql.Append($" ORDER BY \"{col}\" {(desc ? "DESC" : "ASC")}, title");
        }
        sql.Append($" LIMIT {limit}");

        using var cmd = Command(sql.ToString(), null, [.. args]);
        using var r = cmd.ExecuteReader();
        var rows = new List<Dictionary<string, object?>>();
        while (r.Read())
        {
            var row = new Dictionary<string, object?>();
            for (int c = 0; c < r.FieldCount; c++) row[r.GetName(c)] = r.IsDBNull(c) ? null : r.GetValue(c);
            rows.Add(row);
        }
        return rows;
    }

    // ---------- helpers ----------

    static string Table(string template) => "t_" + template.Replace('-', '_');

    static string SqlType(PropDef p) => p.Type is "number" or "rollup" ? "REAL" : "TEXT";

    // A link column keeps the first linked id, for a lookup. All links are in the refs table.
    static object? Column(PropDef p, JsonNode? v) => v switch
    {
        null => null,
        JsonObject o when o["$link"] is JsonArray ids => ids.Count > 0 ? ids[0]!.GetValue<string>() : null,
        JsonValue x when p.Type == "number" && x.TryGetValue<double>(out var d) => d,
        JsonValue x => x.ToString(),
        _ => v.ToJsonString(),
    };

    static RefRow Ref(SqliteDataReader r) =>
        new(r.GetString(0), r.GetString(1), r.GetString(2), r.IsDBNull(3) ? null : r.GetString(3), r.GetString(4));

    SqliteCommand Command(string sql, SqliteTransaction? tx, params (string, object?)[] args)
    {
        var cmd = db.CreateCommand();
        cmd.CommandText = sql;
        cmd.Transaction = tx;
        foreach (var (k, v) in args) cmd.Parameters.AddWithValue(k, v ?? DBNull.Value);
        return cmd;
    }

    void Exec(string sql, SqliteTransaction? tx = null, params (string, object?)[] args)
    {
        using var cmd = Command(sql, tx, args);
        cmd.ExecuteNonQuery();
    }

    object? Scalar(string sql, SqliteTransaction? tx = null, params (string, object?)[] args)
    {
        using var cmd = Command(sql, tx, args);
        var v = cmd.ExecuteScalar();
        return v is DBNull ? null : v;
    }

    List<T> Rows<T>(string sql, Func<SqliteDataReader, T> map, (string, object?)? arg = null, SqliteTransaction? tx = null)
    {
        using var cmd = Command(sql, tx, arg is { } a ? [a] : []);
        using var r = cmd.ExecuteReader();
        var list = new List<T>();
        while (r.Read()) list.Add(map(r));
        return list;
    }
}
