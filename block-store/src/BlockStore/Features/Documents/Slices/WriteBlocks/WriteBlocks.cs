using System.Text.Json.Nodes;
using BlockStore.Features.Documents.Domain;
using BlockStore.Plugins.Messages;
using BlockStore.Plugins.Storage;

namespace BlockStore.Features.Documents.Slices.WriteBlocks;

/// <summary>
/// One change to the block tree.
/// <list type="bullet">
/// <item><c>insert</c>: <c>Blocks</c> under <c>Parent</c> (null = top), after the block <c>After</c> (null = first).</item>
/// <item><c>update</c>: replaces the <c>Data</c> of <c>Block</c>.</item>
/// <item><c>move</c>: puts <c>Block</c> under <c>Parent</c>, after <c>After</c>.</item>
/// <item><c>delete</c>: removes <c>Block</c> and its children.</item>
/// </list>
/// </summary>
public sealed record BlockOp(
    string Op,
    string? Block = null,
    string? Parent = null,
    string? After = null,
    JsonObject? Data = null,
    IReadOnlyList<BlockInput>? Blocks = null);

/// <summary>Applies all operations, or none. <paramref name="ExpectedVersion"/> is the version that the writer read.</summary>
public sealed record WriteBlocksCommand(string Document, long ExpectedVersion, IReadOnlyList<BlockOp> Ops) : ICommand<DocumentRef>;

public sealed class WriteBlocksHandler(
    DocumentResolver resolver,
    IRepository<Document> documents,
    IRepository<Block> blocks,
    BlockTypeRegistry types,
    BlockTree tree,
    ChangeFeed changes) : IHandler<WriteBlocksCommand, DocumentRef>
{
    public async Task<Result<DocumentRef>> HandleAsync(WriteBlocksCommand command, CancellationToken ct)
    {
        var document = await resolver.FindAsync(command.Document, ct);
        if (document is null)
        {
            return new Error("not_found", $"no document '{command.Document}'");
        }

        if (document.Version != command.ExpectedVersion)
        {
            return new Error("conflict", $"version is {document.Version}, not {command.ExpectedVersion}: read the document again");
        }

        var all = (await blocks.ListAsync(b => b.DocumentId == document.Id, ct)).ToDictionary(b => b.Id);
        var problems = Check(command.Ops, all);
        if (problems.Count > 0)
        {
            return new Error("invalid", string.Join("; ", problems));
        }

        var top = document.Content.ToList();
        foreach (var op in command.Ops)
        {
            switch (op.Op)
            {
                case "insert":
                    var ids = await tree.AddAsync(document.Id, op.Parent, op.Blocks!, ct);
                    await EditListAsync(op.Parent, top, all, list => Insert(list, op.After, ids), ct);
                    foreach (var b in await blocks.ListAsync(b => ids.Contains(b.Id), ct))
                    {
                        all[b.Id] = b;
                    }

                    break;
                case "update":
                    all[op.Block!] = await SaveAsync(all[op.Block!] with { Data = op.Data! }, ct);
                    break;
                case "move":
                    var moved = all[op.Block!];
                    await EditListAsync(moved.ParentId, top, all, list => list.Remove(moved.Id), ct);
                    all[moved.Id] = await SaveAsync(moved with { ParentId = op.Parent }, ct);
                    await EditListAsync(op.Parent, top, all, list => Insert(list, op.After, [moved.Id]), ct);
                    break;
                case "delete":
                    var removed = all[op.Block!];
                    await EditListAsync(removed.ParentId, top, all, list => list.Remove(removed.Id), ct);
                    await tree.RemoveAsync(removed.Id, ct);
                    all.Remove(removed.Id);
                    break;
            }
        }

        var saved = await documents.SaveAsync(document with { Content = top }, command.ExpectedVersion, (d, v) => d with { Version = v }, ct);
        if (saved.Conflict)
        {
            return new Error("conflict", $"version is {saved.ActualVersion}: another writer was first");
        }

        await changes.PublishAsync(new Change(document.Id, document.Key, "blocks", saved.Saved!.Version, DateTimeOffset.UtcNow), ct);
        return DocumentRef.Of(saved.Saved);
    }

    private List<string> Check(IReadOnlyList<BlockOp> ops, Dictionary<string, Block> all)
    {
        var problems = new List<string>();
        foreach (var op in ops)
        {
            if (op.Op is "update" or "move" or "delete" && (op.Block is null || !all.ContainsKey(op.Block)))
            {
                problems.Add($"{op.Op}: no block '{op.Block}' in this document");
            }

            if (op.Parent is { } parent && !all.ContainsKey(parent))
            {
                problems.Add($"{op.Op}: no parent '{parent}' in this document");
            }

            if (op.Op == "update" && op.Block is { } id && all.TryGetValue(id, out var block))
            {
                problems.AddRange(op.Data is null ? ["update: 'data' is required"] : types.Validate(block.Type, op.Data));
            }

            if (op.Op == "insert")
            {
                problems.AddRange(op.Blocks is { Count: > 0 } inputs ? tree.Validate(inputs) : ["insert: 'blocks' is required"]);
            }

            if (op.Op is not ("insert" or "update" or "move" or "delete"))
            {
                problems.Add($"unknown op '{op.Op}'");
            }
        }

        return problems;
    }

    private async Task EditListAsync(string? parentId, List<string> top, Dictionary<string, Block> all, Action<List<string>> edit, CancellationToken ct)
    {
        if (parentId is null)
        {
            edit(top);
            return;
        }

        var list = all[parentId].Content.ToList();
        edit(list);
        all[parentId] = await SaveAsync(all[parentId] with { Content = list }, ct);
    }

    private static void Insert(List<string> list, string? after, IReadOnlyList<string> ids) =>
        list.InsertRange(after is null ? 0 : list.IndexOf(after) + 1, ids);

    private async Task<Block> SaveAsync(Block block, CancellationToken ct) =>
        (await blocks.SaveAsync(block, null, (b, v) => b with { Version = v }, ct)).Saved!;
}
