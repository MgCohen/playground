namespace DocKit.Features.Documents.Domain;

using DocKit.Features.Documents.Domain.Shared;
using DocKit.Features.Library.Domain.Shared;

public interface ILibrary {
    string Guide { get; }

    IReadOnlyDictionary<string, BlockDef> Blocks { get; }

    IReadOnlyDictionary<string, TemplateDef> Templates { get; }

    BlockDef Block(string id);

    TemplateDef Template(string id);

    string Page(string format);

    string? Render(string blockId, string format);
}
