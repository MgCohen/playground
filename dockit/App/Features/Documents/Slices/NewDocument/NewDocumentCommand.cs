using System.CommandLine;
using System.Text.Json.Nodes;
using DocKit.Host;

namespace DocKit.Features.Documents.Slices.NewDocument;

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
            new JsonObject((p.GetValue(props) ?? []).Select(kv => kv.Split('=', 2)).Where(kv => kv.Length == 2)
                .Select(kv => KeyValuePair.Create(kv[0], (JsonNode?)Cli.Value(kv[1])))))));
        return c;
    }
}
