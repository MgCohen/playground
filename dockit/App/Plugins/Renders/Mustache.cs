using Stubble.Core;
using Stubble.Core.Builders;

namespace DocKit.Plugins.Renders;

// Mustache renders (open question Q3, default). HTML escapes each {{value}}; Markdown and other formats do not.
public sealed class Mustache
{
    readonly StubbleVisitorRenderer html = new StubbleBuilder().Build();
    readonly StubbleVisitorRenderer plain = new StubbleBuilder().Configure(s => s.SetEncodingFunction(x => x)).Build();

    public string Render(string format, string template, object view) =>
        (format == "html" ? html : plain).Render(template, view);
}
