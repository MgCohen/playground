namespace BlockStore.Web.Components.Blocks;

/// <summary>
/// Extension point of the render: one Razor component for each block type.
/// A new block type in the store needs one entry here, or it shows as <see cref="UnknownBlock"/>.
/// </summary>
public sealed class BlockViews
{
    private readonly Dictionary<string, Type> byType = new()
    {
        ["view"] = typeof(ViewBlock),
    };

    public BlockViews()
    {
        foreach (var type in Features.Documents.BlockTypes.TextBlockType.Builtin)
        {
            byType[type] = typeof(TextBlock);
        }
    }

    public void Register(string type, Type component) => byType[type] = component;

    public Type For(string type) => byType.GetValueOrDefault(type, typeof(UnknownBlock));
}
