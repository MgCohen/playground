namespace DocKit.Features.Documents.Domain.Shared;

public sealed record TemplateDef(string Id, string Name, List<PropDef> Props, List<SlotDef> Slots) {
    public PropDef? Prop(string idOrName) =>
        Props.FirstOrDefault(p => p.Id == idOrName)
        ?? Props.FirstOrDefault(p => string.Equals(p.Name, idOrName, StringComparison.OrdinalIgnoreCase));

    public SlotDef? Slot(string id) => Slots.FirstOrDefault(s => s.Id == id);
}
