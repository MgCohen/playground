using System.CommandLine;
using DocKit.Host;

namespace DocKit.Features.Relations.Slices.Reindex;

public static class ReindexCommand
{
    public static Command Create(Cli cli)
    {
        var c = new Command("reindex", "Make the index again from the JSON files.");
        c.SetAction(p => cli.Send(p, () => new ReindexRequest()));
        return c;
    }
}
