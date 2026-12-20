using DocKit.Host;
using DocKit.Plugins.Store;

namespace DocKit.Plugins.Index;

// Calculates the stored rollups of one document from the documents that link to it.
public sealed class Rollups(IndexDb db, LibraryFiles library)
{
    public void Update(string id)
    {
        if (db.Scalar("SELECT template FROM docs WHERE id=$id", ("$id", id)) is not string template) return;
        foreach (var p in library.Template(template).Props.Where(p => p.Rollup is not null))
        {
            var r = p.Rollup!;
            var aggregate = r.Fn switch
            {
                "count" => "COUNT(*)",
                "sum" => $"COALESCE(SUM(c.\"{r.Prop}\"), 0)",
                _ => throw new DocKitException($"Unknown rollup function '{r.Fn}'."),
            };
            var value = db.Scalar($"""
                SELECT {aggregate} FROM "{SqliteIndex.Table(r.Template)}" c
                JOIN refs l ON l.src = c.id AND l.kind = 'link' AND l.field = $f AND l.dst = $id
                """, ("$f", "props." + r.Via), ("$id", id));
            db.Exec($"UPDATE \"{SqliteIndex.Table(template)}\" SET \"{p.Id}\" = $v WHERE id = $id", ("$v", value), ("$id", id));
        }
    }
}
