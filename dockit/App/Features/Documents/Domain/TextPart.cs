namespace DocKit.Features.Documents.Domain;

public sealed record TextPart(string? Literal = null, string? Ref = null, string? Prop = null) {
    public bool IsRef => Ref is not null;
}
