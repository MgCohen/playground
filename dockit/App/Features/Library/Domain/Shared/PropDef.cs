namespace DocKit.Features.Library.Domain.Shared;

public sealed record PropDef(string Id, string Name, string Type, string? Target = null, RollupDef? Rollup = null);
