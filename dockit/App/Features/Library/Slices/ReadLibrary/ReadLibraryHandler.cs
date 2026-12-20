namespace DocKit.Features.Library.Slices.ReadLibrary;

using DocKit.Features.Library.Infrastructure;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Commands;

sealed class ReadLibraryHandler(LibraryFiles files) : CommandHandler<ReadLibraryCommand, ReadLibraryResult> {
    public override Task<Result<ReadLibraryResult>> HandleAsync(IEnvelope<ReadLibraryCommand> envelope) =>
        Task.FromResult<Result<ReadLibraryResult>>(new ReadLibraryResult(files.Snapshot));
}
