using System.CommandLine;
using DocKit.Host;
using DocKit.Plugins.Store;

namespace DocKit.Features.Library.Slices.ListLibrary;

// The library for the agent: the library guide, the blocks with their guides and schemas, and the templates.
public sealed record ListLibraryRequest : IRequest<ListLibraryResponse>;

public sealed record ListLibraryResponse(string Guide, List<BlockDef> Blocks, List<TemplateDef> Templates);

public sealed class ListLibraryHandler(LibraryFiles library) : IHandler<ListLibraryRequest, ListLibraryResponse>
{
    public ListLibraryResponse Handle(ListLibraryRequest request) =>
        new(library.Guide, library.Blocks.Values.OrderBy(b => b.Id).ToList(), library.Templates.Values.OrderBy(t => t.Id).ToList());
}

public static class ListLibraryCommand
{
    public static Command Create(Cli cli)
    {
        var c = new Command("library", "List the library guide, the blocks and the templates.");
        c.SetAction(p => cli.Send(p, () => new ListLibraryRequest()));
        return c;
    }
}
