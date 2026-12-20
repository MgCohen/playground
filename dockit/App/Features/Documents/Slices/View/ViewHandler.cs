namespace DocKit.Features.Documents.Slices.View;

using System.Text.RegularExpressions;
using DocKit.Features.Documents.Domain;
using DocKit.Plugins.Cli.Domain;
using DocKit.Features.Documents.Domain.Shared;
using DocKit.Plugins.Cli.Handlers.Requests;
using DocKit.Features.Documents.Infrastructure;

sealed partial class ViewHandler(ILibrary library, IndexQueries index, DocReader reader)
    : DocKitHandler<ViewRequest, ViewResponse> {
    protected override Task<ViewResponse> Handle(ViewRequest request, CancellationToken ct) {
        var template = library.Template(request.Template);
        var where = (request.Where ?? "")
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var rows = index.View(template.Id, where.Select(FilterOf), request.Sort, request.Desc, request.Limit);
        var columns = new[] { "title" }.Concat(template.Props.Select(p => p.Name)).ToList();
        return Task.FromResult(new ViewResponse(template.Id, columns, [.. rows.Select(r => Cells(template, r))]));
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
            ? row[p.Id] is string id ? reader.Title(id) ?? id : null
            : row[p.Id]?.ToString())];
}
