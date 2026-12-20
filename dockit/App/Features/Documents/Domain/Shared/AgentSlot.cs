namespace DocKit.Features.Documents.Domain.Shared;

using DocKit.Features.Documents.Domain.Shared;
using DocKit.Features.Library.Domain.Shared;

public sealed record AgentSlot(
    string Slot,
    string Block,
    string Instructions,
    string? Use,
    string? Avoid,
    bool Filled,
    Dictionary<string, FieldDef> Shape,
    List<AgentField> Fields);
