namespace DocKit.Features.Documents.Slices.FillSheet;

using DocKit.Features.Documents.Domain;
using DocKit.Plugins.Cli.Domain;
using DocKit.Plugins.Cli.Handlers.Requests;

sealed class FillSheetHandler(IDocs docs, AgentOutput agent) : DocKitHandler<FillSheetRequest, FillSheetResponse> {
    protected override Task<FillSheetResponse> Handle(FillSheetRequest request, CancellationToken ct) =>
        Task.FromResult(new FillSheetResponse(agent.Build(docs.Get(docs.One(request.Doc))!)));

    protected override string Shown(FillSheetResponse response) => JsonText.Write(response.Sheet);
}
