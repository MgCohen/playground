namespace DocKit.Features.Documents.Domain.Shared;

public sealed record AgentDoc(
    string Doc,
    string Title,
    string Template,
    string LibraryGuide,
    string Context,
    List<AgentProp> Props,
    List<AgentSlot> Slots);
