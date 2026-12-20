namespace DocKit.Features.Documents.Domain.Shared;

public sealed record BlockDef(string Id, Dictionary<string, FieldDef> Schema, BlockGuide? Guide = null);
