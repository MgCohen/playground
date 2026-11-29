using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace BlockStore.Web.Components.Blocks;

/// <summary>Renders one HTML element with a tag that the block type selects (h1, h2, p, li).</summary>
public sealed class DynamicElement : ComponentBase
{
    [Parameter]
    public string Tag { get; set; } = "div";

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, Tag);
        builder.AddContent(1, ChildContent);
        builder.CloseElement();
    }
}
