namespace DocKit.Features.Library.Domain.Shared;

public sealed record LibrarySnapshot(
    string Guide,
    Dictionary<string, BlockDef> Blocks,
    Dictionary<string, TemplateDef> Templates,
    Dictionary<string, string> Renders,
    Dictionary<string, string> Pages);
