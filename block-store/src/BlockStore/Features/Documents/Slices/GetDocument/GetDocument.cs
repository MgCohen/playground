using BlockStore.Features.Documents.Domain;
using BlockStore.Plugins.Messages;

namespace BlockStore.Features.Documents.Slices.GetDocument;

/// <summary>Reads a page by key (SPEC-1) or id, with the live part of each block.</summary>
public sealed record GetDocumentCommand(string KeyOrId) : ICommand<DocumentView>;

public sealed class GetDocumentHandler(DocumentResolver resolver) : IHandler<GetDocumentCommand, DocumentView>
{
    public async Task<Result<DocumentView>> HandleAsync(GetDocumentCommand command, CancellationToken ct)
    {
        var document = await resolver.FindAsync(command.KeyOrId, ct);
        if (document is null)
        {
            return new Error("not_found", $"no document '{command.KeyOrId}'");
        }

        return await resolver.ResolveAsync(document, ct);
    }
}
