using DocKit.Host;
using DocKit.Plugins.Store;

namespace DocKit.Features.Library.Slices.ListTemplates;

public sealed record ListTemplatesRequest : IRequest<ListTemplatesResponse>;

public sealed record ListTemplatesResponse(List<TemplateDef> Templates);

public sealed class ListTemplatesHandler(FileStore store) : IHandler<ListTemplatesRequest, ListTemplatesResponse>
{
    public ListTemplatesResponse Handle(ListTemplatesRequest request) =>
        new(store.Templates.Values.OrderBy(t => t.Id).ToList());
}
