namespace DocKit.Features.Relations.Slices.View;

using System.Text.RegularExpressions;
using DocKit.Plugins.Store.Domain;
using DocKit.Plugins.Store.Domain.Shared;
using DocKit.Plugins.Store.Handlers.Requests;
using DocKit.Plugins.Store.Infrastructure;

sealed partial class ViewHandler(ILibrary library, IndexQueries index, IDocs docs)
    : DocKitHandler<ViewRequest, ViewResponse> {
    protected override ViewResponse Handle(ViewRequest request) {
        var template = library.Template(request.Template);
        var where = (request.Where ?? "")
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var rows = index.View(template.Id, where.Select(FilterOf), request.Sort, request.Desc, request.Limit);
        var columns = new[] { "title" }.Concat(template.Props.Select(p => p.Name)).ToList();
        return new(template.Id, columns, [.. rows.Select(r => Cells(template, r))]);
    }

    protected override string Shown(ViewResponse response) => string.Join(Environment.NewLine,
        response.Rows
            .Select(row => string.Join(" | ", row.Select(c => c ?? "")))
            .Prepend(string.Join(" | ", response.Columns)));

    static Filter FilterOf(string text) {
        var match = FilterText().Match(text);
        return match.Success
            ? new Filter(match.Groups[1].Value.Trim(), match.Groups[2].Value, match.Groups[3].Value.Trim())
            : throw new DocKitException($"Filter '{text}' has no operator.");
    }

    [GeneratedRegex(@"^(.+?)(!=|<=|>=|=|<|>)(.*)$")]
    private static partial Regex FilterText();

    string?[] Cells(TemplateDef template, Dictionary<string, object?> row) =>
        [row["title"]?.ToString(), .. template.Props.Select(p => p.Type == "link"
            ? row[p.Id] is string id ? docs.Title(id) ?? id : null
            : row[p.Id]?.ToString())];
}
