using System.Security.Cryptography;
using System.Text;
using DocKit.Plugins.Store;

namespace DocKit.Plugins.Index;

// Keeps the index in step with the JSON files: makes the tables, finds a stale index at start,
// rebuilds it from all files, and updates it after one save. The tables:
//   docs      id, template, title, path, file time
//   refs      one row for each link and each reference (one shared table for all relations, Q8 default)
//   t_<tpl>   one table for each template, one column for each property id; rollups are stored
//   meta      the hash of the templates, to find a template change
public sealed class SqliteIndex
{
    readonly IndexDb db;
    readonly IndexWriter writer;
    readonly Rollups rollups;
    readonly LibraryFiles library;
    readonly DocumentFiles files;

    public SqliteIndex(IndexDb db, IndexWriter writer, Rollups rollups, LibraryFiles library, DocumentFiles files)
    {
        (this.db, this.writer, this.rollups, this.library, this.files) = (db, writer, rollups, library, files);
        db.Exec("""
            CREATE TABLE IF NOT EXISTS meta(key TEXT PRIMARY KEY, value TEXT);
            CREATE TABLE IF NOT EXISTS docs(id TEXT PRIMARY KEY, template TEXT NOT NULL, title TEXT NOT NULL, path TEXT NOT NULL, mtime INTEGER NOT NULL);
            CREATE INDEX IF NOT EXISTS docs_title ON docs(title COLLATE NOCASE);
            CREATE TABLE IF NOT EXISTS refs(src TEXT NOT NULL, field TEXT NOT NULL, dst TEXT NOT NULL, dst_prop TEXT, kind TEXT NOT NULL);
            CREATE INDEX IF NOT EXISTS refs_src ON refs(src);
            CREATE INDEX IF NOT EXISTS refs_dst ON refs(dst, field);
            """);
        if (IsStale()) Rebuild();
    }

    public static string Table(string template) => "t_" + template.Replace('-', '_');

    public int Rebuild()
    {
        var count = 0;
        db.InTransaction(() =>
        {
            ResetTables();
            foreach (var f in files.Files())
            {
                writer.Write(DocumentFiles.Read(f), f);
                count++;
            }
            foreach (var id in db.Rows("SELECT id FROM docs", r => r.GetString(0))) rollups.Update(id);
            db.Exec("INSERT OR REPLACE INTO meta VALUES('templates', $h)", ("$h", TemplatesHash()));
        });
        return count;
    }

    // After a save: the rows of the document, then the rollups of each document it links to, before and after.
    public void Update(DocumentRecord doc, string path) => db.InTransaction(() =>
    {
        var before = LinkTargets(doc.Id);
        writer.Write(doc, path);
        foreach (var target in before.Union(LinkTargets(doc.Id)).Append(doc.Id)) rollups.Update(target);
    });

    // Stale: a file changed, moved or was deleted outside DocKit, or a template changed (Q9 default: check at start).
    bool IsStale()
    {
        if (db.Scalar("SELECT value FROM meta WHERE key='templates'") as string != TemplatesHash()) return true;
        var indexed = db.Rows("SELECT path, mtime FROM docs", r => (r.GetString(0), r.GetInt64(1))).ToHashSet();
        return !indexed.SetEquals(files.Files().Select(f => (Path.GetFullPath(f), File.GetLastWriteTimeUtc(f).Ticks)));
    }

    void ResetTables()
    {
        foreach (var t in db.Rows("SELECT name FROM sqlite_master WHERE type='table' AND name LIKE 't\\_%' ESCAPE '\\'", r => r.GetString(0)))
            db.Exec($"DROP TABLE \"{t}\"");
        db.Exec("DELETE FROM docs; DELETE FROM refs;");
        foreach (var t in library.Templates.Values)
        {
            var columns = string.Concat(t.Props.Select(p => $", \"{p.Id}\" {(p.Type is "number" or "rollup" ? "REAL" : "TEXT")}"));
            db.Exec($"CREATE TABLE \"{Table(t.Id)}\"(id TEXT PRIMARY KEY, title TEXT NOT NULL{columns})");
        }
    }

    string TemplatesHash() =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\n", library.Templates.Values.OrderBy(t => t.Id).Select(JsonText.Write)))));

    List<string> LinkTargets(string id) =>
        db.Rows("SELECT DISTINCT dst FROM refs WHERE src=$id AND kind='link'", r => r.GetString(0), ("$id", id));
}
