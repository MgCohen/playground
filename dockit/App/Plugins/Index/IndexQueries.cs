using System.Globalization;
using System.Text;
using DocKit.Host;
using DocKit.Plugins.Store;
using Microsoft.Data.Sqlite;

namespace DocKit.Plugins.Index;

public sealed record RefRow(string Src, string Field, string Dst, string? DstProp, string Kind);

public sealed record Filter(string Prop, string Op, string Value);

// The reads of the index.
public sealed class IndexQueries(IndexDb db, LibraryFiles library)
{
    static readonly string[] Operators = ["=", "!=", "<", ">", "<=", ">="];

    public List<string> FindByTitle(string title) =>
        db.Rows("SELECT id FROM docs WHERE title=$t COLLATE NOCASE", r => r.GetString(0), ("$t", title));

    public object? Stored(string id, string template, string propId) =>
        db.Scalar($"SELECT \"{propId}\" FROM \"{IndexTables.Of(template)}\" WHERE id=$id", ("$id", id));

    public List<RefRow> Refs(string id) =>
        db.Rows("SELECT src, field, dst, dst_prop, kind FROM refs WHERE src=$id ORDER BY field", Ref, ("$id", id));

    public List<RefRow> Backlinks(string id) =>
        db.Rows("SELECT src, field, dst, dst_prop, kind FROM refs WHERE dst=$id ORDER BY src, field", Ref, ("$id", id));

    // The rows of one template table, with filters, one sort column and a limit.
    public List<Dictionary<string, object?>> View(string template, IEnumerable<Filter> filters, string? sort, bool desc, int limit)
    {
        var tpl = library.Template(template);
        var sql = new StringBuilder($"SELECT * FROM \"{IndexTables.Of(tpl.Id)}\" WHERE 1=1");
        var args = new List<(string, object?)>();
        foreach (var f in filters)
        {
            if (!Operators.Contains(f.Op)) throw new DocKitException($"Unknown operator '{f.Op}'.");
            sql.Append($" AND \"{Column(tpl, f.Prop)}\" {f.Op} $w{args.Count}");
            args.Add(($"$w{args.Count}", double.TryParse(f.Value, CultureInfo.InvariantCulture, out var d) ? d : f.Value));
        }
        if (sort is not null) sql.Append($" ORDER BY \"{Column(tpl, sort)}\" {(desc ? "DESC" : "ASC")}, title");
        sql.Append($" LIMIT {limit}");
        return db.Rows(sql.ToString(), Row, [.. args]);
    }

    static string Column(TemplateDef tpl, string prop) =>
        prop == "title" ? "title" : tpl.Prop(prop)?.Id ?? throw new DocKitException($"'{prop}' is not a property of '{tpl.Id}'.");

    static Dictionary<string, object?> Row(SqliteDataReader r) =>
        Enumerable.Range(0, r.FieldCount).ToDictionary(r.GetName, c => r.IsDBNull(c) ? null : r.GetValue(c));

    static RefRow Ref(SqliteDataReader r) =>
        new(r.GetString(0), r.GetString(1), r.GetString(2), r.IsDBNull(3) ? null : r.GetString(3), r.GetString(4));
}
