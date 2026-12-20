using System.Text.RegularExpressions;
using DocKit.Host;
using DocKit.Plugins.Index;
using DocKit.Plugins.Store;
using DocKit.Plugins.Text;

namespace DocKit.Features.Relations.Slices.View;

// A table of the documents of one template: filter, sort, lookup through links, stored rollups.
//   Where: "Status=draft", "Effort>2". Sort: a property name.
public sealed record ViewRequest(string Template, string[]? Where = null, string? Sort = null, bool Desc = false, int Limit = 50)
    : IRequest<ViewResponse>;

public sealed record ViewResponse(string Template, string[] Columns, List<string?[]> Rows);

public sealed partial class ViewHandler(LibraryFiles library, IndexQueries index, IDocs docs) : IHandler<ViewRequest, ViewResponse>
{
    [GeneratedRegex(@"^(.+?)(!=|<=|>=|=|<|>)(.*)$")]
    private static partial Regex FilterText();

    public ViewResponse Handle(ViewRequest request)
    {
        var tpl = library.Template(request.Template);
        var where = (request.Where ?? []).Select(w =>
        {
            var m = FilterText().Match(w);
            if (!m.Success) throw new DocKitException($"Filter '{w}' has no operator.");
            return new Filter(m.Groups[1].Value.Trim(), m.Groups[2].Value, m.Groups[3].Value.Trim());
        });
        var rows = index.View(tpl.Id, where, request.Sort, request.Desc, request.Limit);

        var columns = new[] { "title" }.Concat(tpl.Props.Select(p => p.Name)).ToArray();
        var table = rows.Select(r => new[] { r["title"]?.ToString() }.Concat(tpl.Props.Select(p => p.Type switch
        {
            // Lookup: the column keeps the linked id; the view shows the title.
            "link" => r[p.Id] is string id ? docs.Title(id) ?? id : null,
            _ => r[p.Id]?.ToString(),
        })).ToArray()).ToList();
        return new(tpl.Id, columns, table);
    }
}
