using System.Text.Json.Nodes;
using DocKit.Plugins.Store;

namespace DocKit.Plugins.Index;

// Writes the index rows of one document: its docs row, its template row and its refs.
public sealed class IndexWriter(IndexDb db, LibraryFiles library)
{
    public void Write(DocumentRecord doc, string path)
    {
        var tpl = library.Template(doc.Template);
        db.Exec("INSERT OR REPLACE INTO docs VALUES($id, $t, $title, $p, $m)",
            ("$id", doc.Id), ("$t", tpl.Id), ("$title", doc.Title), ("$p", Path.GetFullPath(path)), ("$m", File.GetLastWriteTimeUtc(path).Ticks));
        WriteRow(doc, tpl);
        WriteRefs(doc);
    }

    // A link column keeps the first linked id, for a lookup. All links are in the refs table.
    void WriteRow(DocumentRecord doc, TemplateDef tpl)
    {
        var stored = tpl.Props.Where(p => p.Type != "rollup").ToList();
        var columns = string.Concat(stored.Select(p => $", \"{p.Id}\""));
        var values = string.Concat(stored.Select((_, i) => $", $v{i}"));
        object? Column(PropDef p) => p.Type == "link" ? doc.Links.GetValueOrDefault(p.Id)?.FirstOrDefault() : doc.Props.GetValueOrDefault(p.Id)?.Column;
        (string, object?)[] args = [("$id", doc.Id), ("$title", doc.Title), .. stored.Select((p, i) => ($"$v{i}", Column(p)))];
        db.Exec($"INSERT OR REPLACE INTO \"{SqliteIndex.Table(tpl.Id)}\"(id, title{columns}) VALUES($id, $title{values})", args);
    }

    void WriteRefs(DocumentRecord doc)
    {
        db.Exec("DELETE FROM refs WHERE src=$id", ("$id", doc.Id));
        foreach (var (prop, ids) in doc.Links)
            foreach (var dst in ids)
                db.Exec("INSERT INTO refs VALUES($s, $f, $d, NULL, 'link')", ("$s", doc.Id), ("$f", "props." + prop), ("$d", dst));
        var refs = doc.Props.Where(kv => kv.Value.Text is not null)
            .SelectMany(kv => kv.Value.Text!.Refs.Select(r => ("props." + kv.Key, r.Ref!, r.Prop!)))
            .Concat(doc.Slots.SelectMany(kv => RefsIn(kv.Value, "slots." + kv.Key)));
        foreach (var (field, dst, prop) in refs)
            db.Exec("INSERT INTO refs VALUES($s, $f, $d, $p, 'ref')", ("$s", doc.Id), ("$f", field), ("$d", dst), ("$p", prop));
    }

    // Each reference in the slot content, with the path of the text field that holds it.
    static IEnumerable<(string Field, string Dst, string Prop)> RefsIn(JsonNode? node, string at) => node switch
    {
        JsonObject r when r["$ref"] is not null => [(at, r["$ref"]!.GetValue<string>(), r["prop"]!.GetValue<string>())],
        JsonObject o => o.SelectMany(kv => RefsIn(kv.Value, $"{at}.{kv.Key}")),
        JsonArray a => a.SelectMany((x, i) => RefsIn(x, x is JsonObject xo && xo["$ref"] is not null ? at : $"{at}[{i}]")),
        _ => [],
    };
}
