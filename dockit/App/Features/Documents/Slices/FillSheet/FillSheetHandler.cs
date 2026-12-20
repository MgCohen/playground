namespace DocKit.Features.Documents.Slices.FillSheet;

using DocKit.Features.Documents.Domain;
using DocKit.Features.Library.Slices.ReadLibrary;
using DocKit.Plugins.Cli.Domain;
using DocKit.Plugins.Cli.Handlers.Requests;
using Umpire.Messages.Contracts;

sealed class FillSheetHandler(
    IBus bus, LibraryView library, IDocs docs, AgentOutput agent)
    : DocKitHandler<FillSheetRequest, FillSheetResponse> {
    protected override async Task<FillSheetResponse> Handle(FillSheetRequest request, CancellationToken ct) {
        library.Load((await bus.Publish(new ReadLibraryCommand(), ct)).Value.Library);
        return new FillSheetResponse(agent.Build(docs.Get(docs.One(request.Doc))!));
    }

    protected override string Shown(FillSheetResponse response) => JsonText.Write(response.Sheet);
}
