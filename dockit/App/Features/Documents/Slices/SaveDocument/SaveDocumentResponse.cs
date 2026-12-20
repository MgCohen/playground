namespace DocKit.Features.Documents.Slices.SaveDocument;

using Umpire.Messages.Contracts;
using Umpire.Vsa.Contracts.Requests;

public sealed record SaveDocumentResponse(string Doc, List<string> Saved, Dictionary<string, List<string>> Errors)
    : IResponse, IExitCode {
    public bool Ok => Errors.Count == 0;

    public int ExitCode => Ok ? 0 : 2;
}
