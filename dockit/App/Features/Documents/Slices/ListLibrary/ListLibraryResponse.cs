namespace DocKit.Features.Documents.Slices.ListLibrary;

using DocKit.Features.Documents.Domain.Shared;
using Umpire.Vsa.Contracts.Requests;

public sealed record ListLibraryResponse(string Guide, List<BlockDef> Blocks, List<TemplateDef> Templates) : IResponse;
