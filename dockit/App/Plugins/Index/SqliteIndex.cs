using System.Text.Json.Nodes;
using DocKit.Plugins.Store;

namespace DocKit.Plugins.Index;

// The writes of the index: a rebuild from all files, and an update after one save.
// At start, a stale index is made again from the files.
public sealed class SqliteIndex
{
    readonly IndexDb db;
    readonly IndexTables tables;
    readonly IndexWriter writer;
    readonly Rollups rollups;
    readonly Freshness freshness;
    readonly DocumentFiles files;

    public SqliteIndex(IndexDb db, IndexTables tables, IndexWriter writer, Rollups rollups, Freshness freshness, DocumentFiles files)
    {
        (this.db, this.tables, this.writer, this.rollups, this.freshness, this.files) = (db, tables, writer, rollups, freshness, files);
        tables.Create();
        if (freshness.IsStale()) Rebuild();
    }

    public int Rebuild()
    {
        var count = 0;
        db.InTransaction(() =>
        {
            tables.Reset();
            foreach (var f in files.Files())
            {
                writer.Write(DocumentFiles.Read(f), f);
                count++;
            }
            foreach (var id in db.Rows("SELECT id FROM docs", r => r.GetString(0))) rollups.Update(id);
            freshness.MarkFresh();
        });
        return count;
    }

    // After a save: the rows of the document, then the rollups of each document it links to, before and after.
    public void Update(JsonObject doc, string path) => db.InTransaction(() =>
    {
        var id = Doc.Id(doc);
        var before = LinkTargets(id);
        writer.Write(doc, path);
        foreach (var target in before.Union(LinkTargets(id)).Append(id)) rollups.Update(target);
    });

    List<string> LinkTargets(string id) =>
        db.Rows("SELECT DISTINCT dst FROM refs WHERE src=$id AND kind='link'", r => r.GetString(0), ("$id", id));
}
