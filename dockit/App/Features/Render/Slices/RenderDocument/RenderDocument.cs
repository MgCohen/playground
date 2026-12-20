using System.CommandLine;
using DocKit.Features.Render.Domain;
using DocKit.Host;
using DocKit.Plugins.Store;
using DocKit.Plugins.Text;

namespace DocKit.Features.Render.Slices.RenderDocument;

// One source, two outputs: html or md for people, agent for the agent (also the fill sheet).
public sealed record RenderDocumentRequest(string Doc, string Format) : IRequest<RenderDocumentResponse>;

public sealed record RenderDocumentResponse(string Doc, string Format, string Content);

public sealed class RenderDocumentHandler(DocumentFiles files, IDocs docs, HumanOutput human, AgentOutput agent)
    : IHandler<RenderDocumentRequest, RenderDocumentResponse>
{
    public RenderDocumentResponse Handle(RenderDocumentRequest request)
    {
        var doc = files.Get(docs.One(request.Doc));
        var content = request.Format == "agent"
            ? JsonText.Write(agent.Build(doc))
            : human.Render(doc, request.Format);
        return new(doc.Id, request.Format, content);
    }
}

// "render" for any format. "sheet" is the agent output, the fill sheet of the agent.
public static class RenderDocumentCommand
{
    public static Command[] Create(Cli cli)
    {
        var doc = new Argument<string>("doc") { Description = "Document id or title" };
        var format = new Option<string>("--format") { DefaultValueFactory = _ => "html", Description = "html, md or agent" };
        var output = new Option<string?>("--out") { Description = "Write to this file" };
        var render = new Command("render", "Render a document for people (html, md) or for the agent (agent).") { doc, format, output };
        render.SetAction(p => cli.Send(p, () => new RenderDocumentRequest(p.GetValue(doc)!, p.GetValue(format)!), r =>
        {
            if (p.GetValue(output) is not { } file) return r.Content;
            File.WriteAllText(file, r.Content);
            return $"wrote {file}";
        }));

        var sheetDoc = new Argument<string>("doc") { Description = "Document id or title" };
        var sheet = new Command("sheet", "The fill sheet: the agent output of a document, with all slots.") { sheetDoc };
        sheet.SetAction(p => cli.Send(p, () => new RenderDocumentRequest(p.GetValue(sheetDoc)!, "agent"), r => r.Content));
        return [render, sheet];
    }
}
