namespace DocKit.Features.Library.Slices.ListLibrary;

using DocKit.Features.Library.Domain.Shared;
using Umpire.Vsa.Contracts.Requests;

public sealed record ListLibraryResponse(string Guide, List<BlockDef> Blocks, List<TemplateDef> Templates) : IResponse;
