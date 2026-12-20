namespace DocKit.Features.Render.Slices.FillSheet;

using DocKit.Features.Render.Domain.Shared;
using Umpire.Vsa.Contracts.Requests;

public sealed record FillSheetResponse(AgentDoc Sheet) : IResponse;
