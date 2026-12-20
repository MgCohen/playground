namespace DocKit.Features.Documents.Domain;

public sealed record SaveResult(List<string> Saved, Dictionary<string, List<string>> Errors);
