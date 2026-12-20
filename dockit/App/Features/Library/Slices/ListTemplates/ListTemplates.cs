using DocKit.Host;
using DocKit.Plugins.Store;

namespace DocKit.Features.Library.Slices.ListTemplates;

public sealed record ListTemplatesRequest : IRequest<ListTemplatesResponse>;

public sealed record ListTemplatesResponse(List<TemplateDef> Templates);

public sealed class ListTemplatesHandler(LibraryFiles library) : IHandler<ListTemplatesRequest, ListTemplatesResponse>
{
    public ListTemplatesResponse Handle(ListTemplatesRequest request) => new(library.Templates.Values.OrderBy(t => t.Id).ToList());
}
