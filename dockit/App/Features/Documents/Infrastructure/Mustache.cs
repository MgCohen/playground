namespace DocKit.Features.Documents.Infrastructure;

using DocKit.Features.Documents.Domain;
using Stubble.Core;
using Stubble.Core.Builders;

public sealed class Mustache : IRenders {
    readonly StubbleVisitorRenderer html = new StubbleBuilder().Build();
    readonly StubbleVisitorRenderer plain = new StubbleBuilder().Configure(s => s.SetEncodingFunction(x => x)).Build();

    public string Render(string format, string template, object view) =>
        (format == "html" ? html : plain).Render(template, view);
}
