namespace DocKit.Features.Render.Slices.FillSheet;

using DocKit.Features.Render.Domain;
using DocKit.Plugins.Store.Domain;
using DocKit.Plugins.Store.Handlers.Requests;
using DocKit.Plugins.Store.Infrastructure;

sealed class FillSheetHandler(DocumentFiles files, IDocs docs, AgentOutput agent)
    : DocKitHandler<FillSheetRequest, FillSheetResponse> {
    protected override FillSheetResponse Handle(FillSheetRequest request) =>
        new(agent.Build(files.Get(docs.One(request.Doc))));

    protected override string Shown(FillSheetResponse response) => JsonText.Write(response.Sheet);
}
