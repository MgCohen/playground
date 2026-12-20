namespace DocKit.Features.Render.Domain.Shared;

using DocKit.Plugins.Store.Domain.Shared;

public sealed record AgentSlot(
    string Slot,
    string Block,
    string Instructions,
    string? Use,
    string? Avoid,
    bool Filled,
    Dictionary<string, FieldDef> Shape,
    List<AgentField> Fields);
