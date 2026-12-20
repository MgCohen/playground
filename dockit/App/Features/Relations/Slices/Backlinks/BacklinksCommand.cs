using System.CommandLine;
using DocKit.Host;

namespace DocKit.Features.Relations.Slices.Backlinks;

public static class BacklinksCommand
{
    public static Command Create(Cli cli)
    {
        var doc = new Argument<string>("doc") { Description = "Document id or title" };
        var c = new Command("backlinks", "Documents that read this document.") { doc };
        c.SetAction(p => cli.Send(p, () => new BacklinksRequest(p.GetValue(doc)!)));
        return c;
    }
}
