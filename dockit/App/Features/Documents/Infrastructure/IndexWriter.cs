namespace DocKit.Features.Documents.Infrastructure;

using System.Text.Json.Nodes;
using DocKit.Features.Documents.Domain;
using DocKit.Features.Documents.Domain.Shared;
using DocKit.Features.Library.Domain.Shared;

public sealed class IndexWriter(IndexDb db, ILibrary library) {
    public void Write(Document doc, string path) {
        var template = library.Template(doc.Template);
        db.Exec("INSERT OR REPLACE INTO docs VALUES($id, $t, $title, $p, $m)",
            ("$id", doc.Id), ("$t", template.Id), ("$title", doc.Title), ("$p", Path.GetFullPath(path)),
            ("$m", File.GetLastWriteTimeUtc(path).Ticks));
        WriteRow(doc, template);
        WriteRefs(doc);
    }

    static object? Column(Document doc, PropDef prop) => prop.Type == "link"
        ? doc.Links.GetValueOrDefault(prop.Id)?.FirstOrDefault()
        : doc.Props.GetValueOrDefault(prop.Id)?.Column;

    static IEnumerable<(string Field, string Dst, string Prop)> RefsIn(JsonNode? node, string at) => node switch {
        JsonObject reference when reference["$ref"] is not null =>
            [(at, reference["$ref"]!.GetValue<string>(), reference["prop"]!.GetValue<string>())],
        JsonObject item => item.SelectMany(kv => RefsIn(kv.Value, $"{at}.{kv.Key}")),
        JsonArray list => list.SelectMany((x, i) =>
            RefsIn(x, x is JsonObject o && o["$ref"] is not null ? at : $"{at}[{i}]")),
        _ => [],
    };

    void WriteRow(Document doc, TemplateDef template) {
        var stored = template.Props.Where(p => p.Type != "rollup").ToList();
        var columns = string.Concat(stored.Select(p => $", \"{p.Id}\""));
        var values = string.Concat(stored.Select((_, i) => $", $v{i}"));
        (string, object?)[] args =
            [("$id", doc.Id), ("$title", doc.Title), .. stored.Select((p, i) => ($"$v{i}", Column(doc, p)))];
        var table = SqliteIndex.Table(template.Id);
        db.Exec($"INSERT OR REPLACE INTO \"{table}\"(id, title{columns}) VALUES($id, $title{values})", args);
    }

    void WriteRefs(Document doc) {
        db.Exec("DELETE FROM refs WHERE src=$id", ("$id", doc.Id));
        foreach (var (prop, ids) in doc.Links) {
            foreach (var dst in ids) {
                db.Exec("INSERT INTO refs VALUES($s, $f, $d, NULL, 'link')",
                    ("$s", doc.Id), ("$f", "props." + prop), ("$d", dst));
            }
        }
        var refs = doc.Props.Where(kv => kv.Value.Text is not null)
            .SelectMany(kv => kv.Value.Text!.Refs.Select(r => ("props." + kv.Key, r.Ref!, r.Prop!)))
            .Concat(doc.Slots.SelectMany(kv => RefsIn(kv.Value, "slots." + kv.Key)));
        foreach (var (field, dst, prop) in refs) {
            db.Exec("INSERT INTO refs VALUES($s, $f, $d, $p, 'ref')",
                ("$s", doc.Id), ("$f", field), ("$d", dst), ("$p", prop));
        }
    }
}
