namespace DocKit.Plugins.Store.Domain.Shared;

public sealed record BlockDef(string Id, Dictionary<string, FieldDef> Schema, BlockGuide? Guide = null);
