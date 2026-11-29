using BlockStore.Plugins.Storage;

namespace BlockStore.Features.Documents.Domain;

/// <summary>Service: validates and saves trees of <see cref="BlockInput"/>. The create and write slices use it.</summary>
public sealed class BlockTree(IRepository<Block> blocks, BlockTypeRegistry types)
{
    public IReadOnlyList<string> Validate(IEnumerable<BlockInput> inputs) =>
        inputs.SelectMany(i => types.Validate(i.Type, i.Data).Select(p => $"{i.Type}: {p}").Concat(Validate(i.Content ?? []))).ToList();

    /// <summary>Saves the blocks and their children. Returns the ids of the top blocks.</summary>
    public async Task<IReadOnlyList<string>> AddAsync(string documentId, string? parentId, IEnumerable<BlockInput> inputs, CancellationToken ct)
    {
        var ids = new List<string>();
        foreach (var input in inputs)
        {
            var id = Ids.New("blk");
            var children = await AddAsync(documentId, id, input.Content ?? [], ct);
            var block = new Block(id, documentId, parentId, input.Type, (System.Text.Json.Nodes.JsonObject)input.Data.DeepClone(), children, 0);
            await blocks.SaveAsync(block, null, (b, v) => b with { Version = v }, ct);
            ids.Add(id);
        }

        return ids;
    }

    public async Task RemoveAsync(string blockId, CancellationToken ct)
    {
        if (await blocks.GetAsync(blockId, ct) is { } block)
        {
            foreach (var child in block.Content)
            {
                await RemoveAsync(child, ct);
            }

            await blocks.DeleteAsync(blockId, ct);
        }
    }
}
