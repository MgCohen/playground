using System.CommandLine;
using System.Text.RegularExpressions;
using DocKit.Features.Documents.Domain;
using DocKit.Host;
using DocKit.Plugins.Index;
using DocKit.Plugins.Store;

namespace DocKit.Features.Documents.Slices.NewDocument;

// Makes a document with empty slots. The context dump stays in the document for a later fill or refill.
public sealed record NewDocumentRequest(string Template, string Title, string? Context = null, Dictionary<string, List<string>>? Props = null)
    : IRequest<NewDocumentResponse>;

public sealed record NewDocumentResponse(string Id, string Template, string[] Slots);

public sealed partial class NewDocumentHandler(LibraryFiles library, DocumentFiles files, SqliteIndex index, PropValues props)
    : IHandler<NewDocumentRequest, NewDocumentResponse>
{
    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NotSlug();

    public NewDocumentResponse Handle(NewDocumentRequest request)
    {
        var tpl = library.Template(request.Template);
        var doc = new DocumentRecord { Id = NewId(request.Title), Template = tpl.Id, Title = request.Title, Context = request.Context ?? "" };
        foreach (var (name, values) in request.Props ?? [])
            props.Set(doc, tpl.Prop(name) ?? throw new DocKitException($"'{name}' is not a property of '{tpl.Id}'."), values);
        index.Update(doc, files.Save(doc));
        return new(doc.Id, tpl.Id, tpl.Slots.Select(s => s.Id).ToArray());
    }

    // The id comes from the title one time. A later rename keeps it.
    string NewId(string title)
    {
        var slug = NotSlug().Replace(title.ToLowerInvariant(), "-").Trim('-');
        var id = slug;
        for (int n = 2; files.Exists(id); n++) id = $"{slug}-{n}";
        return id;
    }
}

public static class NewDocumentCommand
{
    public static Command Create(Cli cli)
    {
        var template = new Argument<string>("template");
        var title = new Option<string>("--title") { Required = true };
        var context = new Option<string?>("--context") { Description = "The context dump: a file, '-' for stdin, or text" };
        var props = new Option<string[]>("--prop") { Description = "Name=Value; more than one is permitted" };
        var c = new Command("new", "Make a document from a template, with empty slots.") { template, title, context, props };
        c.SetAction(p => cli.Send(p, () => new NewDocumentRequest(
            p.GetValue(template)!, p.GetValue(title)!,
            p.GetValue(context) is { } ctx ? Cli.ReadText(ctx) : null,
            (p.GetValue(props) ?? []).Select(kv => kv.Split('=', 2)).Where(kv => kv.Length == 2)
                .GroupBy(kv => kv[0]).ToDictionary(g => g.Key, g => g.Select(kv => kv[1]).ToList()))));
        return c;
    }
}
