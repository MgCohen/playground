namespace DocKit.Features.Documents.Infrastructure;

using DocKit.Plugins.Cli.Domain;
using System.Security.Cryptography;
using System.Text;
using DocKit.Features.Documents.Domain;

public sealed class SqliteIndex {
    const string Tables = """
        CREATE TABLE IF NOT EXISTS meta(key TEXT PRIMARY KEY, value TEXT);
        CREATE TABLE IF NOT EXISTS docs(
            id TEXT PRIMARY KEY, template TEXT NOT NULL, title TEXT NOT NULL,
            path TEXT NOT NULL, mtime INTEGER NOT NULL);
        CREATE INDEX IF NOT EXISTS docs_title ON docs(title COLLATE NOCASE);
        CREATE TABLE IF NOT EXISTS refs(
            src TEXT NOT NULL, field TEXT NOT NULL, dst TEXT NOT NULL, dst_prop TEXT, kind TEXT NOT NULL);
        CREATE INDEX IF NOT EXISTS refs_src ON refs(src);
        CREATE INDEX IF NOT EXISTS refs_dst ON refs(dst, field);
        """;

    readonly IndexDb db;
    readonly IndexWriter writer;
    readonly Rollups rollups;
    readonly ILibrary library;
    readonly DocumentFolder files;
    bool ready;

    public SqliteIndex(IndexDb db, IndexWriter writer, Rollups rollups, ILibrary library, DocumentFolder files) {
        (this.db, this.writer, this.rollups, this.library, this.files) = (db, writer, rollups, library, files);
    }

    public IndexDb Db {
        get {
            if (!ready) {
                ready = true;
                db.Exec(Tables);
                if (IsStale()) {
                    Rebuild();
                }
            }
            return db;
        }
    }

    public static string Table(string template) => "t_" + template.Replace('-', '_');

    public void Rebuild() => Db.InTransaction(() => {
        ResetTables();
        foreach (var file in files.Files()) {
            writer.Write(DocumentFolder.Read(file), file);
        }
        foreach (var id in Db.Rows("SELECT id FROM docs", r => r.GetString(0))) {
            rollups.Update(id);
        }
        Db.Exec("INSERT OR REPLACE INTO meta VALUES('templates', $h)", ("$h", TemplatesHash()));
    });

    public void Update(Document doc, string path) => Db.InTransaction(() => {
        var before = LinkTargets(doc.Id);
        writer.Write(doc, path);
        foreach (var target in before.Union(LinkTargets(doc.Id)).Append(doc.Id)) {
            rollups.Update(target);
        }
    });

    bool IsStale() {
        if (Db.Scalar("SELECT value FROM meta WHERE key='templates'") as string != TemplatesHash()) {
            return true;
        }
        var indexed = Db.Rows("SELECT path, mtime FROM docs", r => (r.GetString(0), r.GetInt64(1))).ToHashSet();
        return !indexed.SetEquals(files.Files().Select(f => (Path.GetFullPath(f), File.GetLastWriteTimeUtc(f).Ticks)));
    }

    void ResetTables() {
        var tables = Db.Rows("SELECT name FROM sqlite_master WHERE type='table' AND name LIKE 't\\_%' ESCAPE '\\'",
            r => r.GetString(0));
        foreach (var table in tables) {
            Db.Exec($"DROP TABLE \"{table}\"");
        }
        Db.Exec("DELETE FROM docs; DELETE FROM refs;");
        foreach (var template in library.Templates.Values) {
            var columns = string.Concat(template.Props.Select(p =>
                $", \"{p.Id}\" {(p.Type is "number" or "rollup" ? "REAL" : "TEXT")}"));
            Db.Exec($"CREATE TABLE \"{Table(template.Id)}\"(id TEXT PRIMARY KEY, title TEXT NOT NULL{columns})");
        }
    }

    string TemplatesHash() {
        var all = string.Join("\n", library.Templates.Values.OrderBy(t => t.Id).Select(JsonText.Write));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(all)));
    }

    List<string> LinkTargets(string id) =>
        Db.Rows("SELECT DISTINCT dst FROM refs WHERE src=$id AND kind='link'", r => r.GetString(0), ("$id", id));
}
