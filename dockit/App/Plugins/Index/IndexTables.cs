using DocKit.Plugins.Store;

namespace DocKit.Plugins.Index;

// The tables of the index:
//   docs      id, template, title, path, file time
//   refs      one row for each $link and each $ref (one shared table for all relations, Q8 default)
//   t_<tpl>   one table for each template, one column for each property id; rollups are stored
//   meta      the hash of the templates, to find a template change
public sealed class IndexTables(IndexDb db, LibraryFiles library)
{
    public static string Of(string template) => "t_" + template.Replace('-', '_');

    public void Create()
    {
        db.Exec("""
            CREATE TABLE IF NOT EXISTS meta(key TEXT PRIMARY KEY, value TEXT);
            CREATE TABLE IF NOT EXISTS docs(id TEXT PRIMARY KEY, template TEXT NOT NULL, title TEXT NOT NULL, path TEXT NOT NULL, mtime INTEGER NOT NULL);
            CREATE INDEX IF NOT EXISTS docs_title ON docs(title COLLATE NOCASE);
            CREATE TABLE IF NOT EXISTS refs(src TEXT NOT NULL, field TEXT NOT NULL, dst TEXT NOT NULL, dst_prop TEXT, kind TEXT NOT NULL);
            CREATE INDEX IF NOT EXISTS refs_src ON refs(src);
            CREATE INDEX IF NOT EXISTS refs_dst ON refs(dst, field);
            """);
    }

    // Empties docs and refs, and makes each template table again from its template.
    public void Reset()
    {
        foreach (var t in db.Rows("SELECT name FROM sqlite_master WHERE type='table' AND name LIKE 't\\_%' ESCAPE '\\'", r => r.GetString(0)))
            db.Exec($"DROP TABLE \"{t}\"");
        db.Exec("DELETE FROM docs; DELETE FROM refs;");
        foreach (var t in library.Templates.Values)
        {
            var columns = string.Concat(t.Props.Select(p => $", \"{p.Id}\" {(p.Type is "number" or "rollup" ? "REAL" : "TEXT")}"));
            db.Exec($"CREATE TABLE \"{Of(t.Id)}\"(id TEXT PRIMARY KEY, title TEXT NOT NULL{columns})");
        }
    }
}
