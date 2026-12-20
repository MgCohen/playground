using System.CommandLine;
using DocKit.Host;

namespace DocKit.Features.Library.Slices.ListBlocks;

public static class ListBlocksCommand
{
    public static Command Create(Cli cli)
    {
        var c = new Command("blocks", "List the blocks of the library, with guides and schemas.");
        c.SetAction(p => cli.Send(p, () => new ListBlocksRequest()));
        return c;
    }
}
