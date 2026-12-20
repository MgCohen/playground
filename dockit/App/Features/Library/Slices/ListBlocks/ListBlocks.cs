using DocKit.Host;
using DocKit.Plugins.Store;

namespace DocKit.Features.Library.Slices.ListBlocks;

public sealed record ListBlocksRequest : IRequest<ListBlocksResponse>;

public sealed record BlockInfo(string Id, string? Use, string? Avoid, Dictionary<string, FieldDef> Schema, string[] Formats);

public sealed record ListBlocksResponse(string LibraryGuide, List<BlockInfo> Blocks);

public sealed class ListBlocksHandler(LibraryFiles library) : IHandler<ListBlocksRequest, ListBlocksResponse>
{
    public ListBlocksResponse Handle(ListBlocksRequest request) => new(library.Guide, library.Blocks.Values.OrderBy(b => b.Id).Select(Info).ToList());

    static BlockInfo Info(BlockDef b) => new(b.Id, b.Guide?.Use, b.Guide?.Avoid, b.Schema,
        Directory.GetFiles(b.Folder, "*.mustache").Select(f => Path.GetFileNameWithoutExtension(f)!).Order().ToArray());
}
