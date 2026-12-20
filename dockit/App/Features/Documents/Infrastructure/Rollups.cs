namespace DocKit.Features.Documents.Infrastructure;

using DocKit.Plugins.Cli.Domain;
using DocKit.Features.Documents.Domain;
using DocKit.Features.Documents.Domain.Shared;
using DocKit.Features.Library.Domain.Shared;

public sealed class Rollups(IndexDb db, ILibrary library) {
    public void Update(string id) {
        if (db.Scalar("SELECT template FROM docs WHERE id=$id", ("$id", id)) is not string template) {
            return;
        }
        foreach (var prop in library.Template(template).Props.Where(p => p.Rollup is not null)) {
            var rollup = prop.Rollup!;
            var value = db.Scalar($"""
                SELECT {Aggregate(rollup)} FROM "{SqliteIndex.Table(rollup.Template)}" c
                JOIN refs l ON l.src = c.id AND l.kind = 'link' AND l.field = $f AND l.dst = $id
                """, ("$f", "props." + rollup.Via), ("$id", id));
            db.Exec($"UPDATE \"{SqliteIndex.Table(template)}\" SET \"{prop.Id}\" = $v WHERE id = $id",
                ("$v", value), ("$id", id));
        }
    }

    static string Aggregate(RollupDef rollup) => rollup.Fn switch {
        "count" => "COUNT(*)",
        "sum" => $"COALESCE(SUM(c.\"{rollup.Prop}\"), 0)",
        _ => throw new DocKitException($"Unknown rollup function '{rollup.Fn}'."),
    };
}
