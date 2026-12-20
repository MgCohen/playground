using System.CommandLine;
using DocKit.Host;

namespace DocKit.Features.Relations.Slices.Refs;

public static class RefsCommand
{
    public static Command Create(Cli cli)
    {
        var doc = new Argument<string>("doc") { Description = "Document id or title" };
        var c = new Command("refs", "Fields of a document that read other documents.") { doc };
        c.SetAction(p => cli.Send(p, () => new RefsRequest(p.GetValue(doc)!)));
        return c;
    }
}
