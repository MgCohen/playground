namespace DocKit.Features.Documents.Slices.FillSheet;

using DocKit.Features.Documents.Domain.Shared;
using DocKit.Features.Library.Domain.Shared;
using Umpire.Vsa.Contracts.Requests;

public sealed record FillSheetResponse(AgentDoc Sheet) : IResponse;
