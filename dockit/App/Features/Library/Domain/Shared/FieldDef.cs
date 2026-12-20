namespace DocKit.Features.Library.Domain.Shared;

public sealed record FieldDef(
    string Type,
    double? Min = null,
    double? Max = null,
    bool Optional = false,
    Dictionary<string, FieldDef>? Of = null,
    string? Block = null,
    Dictionary<string, FieldDef>? Fields = null);
