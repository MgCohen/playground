namespace DocKit.Features.Documents.Domain.Shared;

public sealed record BlockGuide(string? Use = null, string? Avoid = null, Dictionary<string, string>? Fields = null);
