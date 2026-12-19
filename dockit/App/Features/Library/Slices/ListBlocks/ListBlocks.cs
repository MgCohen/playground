using System.Text.Json.Nodes;
using DocKit.Host;
using DocKit.Plugins.Store;

namespace DocKit.Features.Library.Slices.ListBlocks;

public sealed record ListBlocksRequest : IRequest<ListBlocksResponse>;

public sealed record BlockInfo(string Id, string? Use, string? Avoid, JsonObject Schema, string[] Formats);

public sealed record ListBlocksResponse(string LibraryGuide, List<BlockInfo> Blocks);

public sealed class ListBlocksHandler(FileStore store) : IHandler<ListBlocksRequest, ListBlocksResponse>
{
    public ListBlocksResponse Handle(ListBlocksRequest request) => new(
        store.LibraryGuide,
        store.Blocks.Values.OrderBy(b => b.Id).Select(b => new BlockInfo(
            b.Id,
            b.Guide["use"]?.GetValue<string>(),
            b.Guide["avoid"]?.GetValue<string>(),
            b.Schema,
            Directory.GetFiles(b.Folder, "*.mustache").Select(Path.GetFileNameWithoutExtension).OfType<string>().Order().ToArray())).ToList());
}
