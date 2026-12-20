namespace DocKit.Plugins.Store.Domain.Shared;

public sealed record RollupDef(string Template, string Via, string Fn, string? Prop = null);
