using System.Text.Json.Nodes;
using DocKit.Plugins.Store;

namespace DocKit.Plugins.Index;

// Writes the index rows of one document: its docs row, its template row and its refs.
public sealed class IndexWriter(IndexDb db, LibraryFiles library)
{
    public void Write(JsonObject doc, string path)
    {
        var id = Doc.Id(doc);
        var tpl = library.Template(Doc.Template(doc));
        db.Exec("INSERT OR REPLACE INTO docs VALUES($id, $t, $title, $p, $m)",
            ("$id", id), ("$t", tpl.Id), ("$title", Doc.Title(doc)), ("$p", Path.GetFullPath(path)), ("$m", File.GetLastWriteTimeUtc(path).Ticks));
        WriteRow(doc, tpl);
        WriteRefs(doc, tpl);
    }

    void WriteRow(JsonObject doc, TemplateDef tpl)
    {
        var props = Doc.Props(doc);
        var stored = tpl.Props.Where(p => p.Type != "rollup").ToList();
        var columns = string.Concat(stored.Select(p => $", \"{p.Id}\""));
        var values = string.Concat(stored.Select((_, i) => $", $v{i}"));
        (string, object?)[] args = [("$id", Doc.Id(doc)), ("$title", Doc.Title(doc)), .. stored.Select((p, i) => ($"$v{i}", Column(p, props[p.Id])))];
        db.Exec($"INSERT OR REPLACE INTO \"{IndexTables.Of(tpl.Id)}\"(id, title{columns}) VALUES($id, $title{values})", args);
    }

    void WriteRefs(JsonObject doc, TemplateDef tpl)
    {
        var id = Doc.Id(doc);
        db.Exec("DELETE FROM refs WHERE src=$id", ("$id", id));
        foreach (var p in tpl.Props.Where(p => p.Type == "link"))
            foreach (var dst in Doc.Props(doc)[p.Id]?["$link"] as JsonArray ?? [])
                db.Exec("INSERT INTO refs VALUES($s, $f, $d, NULL, 'link')", ("$s", id), ("$f", "props." + p.Id), ("$d", dst!.GetValue<string>()));
        foreach (var (field, dst, prop) in RefsIn(doc, ""))
            db.Exec("INSERT INTO refs VALUES($s, $f, $d, $p, 'ref')", ("$s", id), ("$f", field), ("$d", dst), ("$p", prop));
    }

    // Each $ref in the props and the slots, with the path of the text field that holds it.
    static IEnumerable<(string Field, string Dst, string Prop)> RefsIn(JsonNode? node, string at) => node switch
    {
        JsonObject r when r["$ref"] is not null => [(at.TrimStart('.'), r["$ref"]!.GetValue<string>(), r["prop"]!.GetValue<string>())],
        JsonObject o => o.Where(kv => kv.Key is "props" or "slots" || at != "").SelectMany(kv => RefsIn(kv.Value, $"{at}.{kv.Key}")),
        JsonArray a => a.SelectMany((x, i) => RefsIn(x, x is JsonObject xo && xo["$ref"] is not null ? at : $"{at}[{i}]")),
        _ => [],
    };

    // A link column keeps the first linked id, for a lookup. All links are in the refs table.
    static object? Column(PropDef p, JsonNode? v) => v switch
    {
        null => null,
        JsonObject o when o["$link"] is JsonArray ids => ids.Count > 0 ? ids[0]!.GetValue<string>() : null,
        JsonValue x when p.Type == "number" && x.TryGetValue<double>(out var d) => d,
        JsonValue x => x.ToString(),
        _ => v.ToJsonString(),
    };
}
