using System.Text.Json.Nodes;
using BlockStore.Features.Collections.Domain;
using BlockStore.Features.Collections.Slices.DefineCollection;
using BlockStore.Features.Collections.Slices.QueryRows;
using BlockStore.Features.Documents.Domain;
using BlockStore.Features.Documents.Slices.CreateDocument;
using BlockStore.Features.Documents.Slices.GetDocument;
using BlockStore.Features.Documents.Slices.SetProperties;
using BlockStore.Features.Documents.Slices.WriteBlocks;
using BlockStore.Features.Templates.Domain;
using BlockStore.Features.Templates.Slices.DefineTemplate;
using BlockStore.Features.Templates.Slices.Instantiate;
using BlockStore.Plugins.Messages;
using BlockStore.Plugins.Storage;

namespace BlockStore.Web.Api;

/// <summary>The HTTP API. Each route only maps the body to a command and sends it. The slices hold all rules.</summary>
public static class StoreApi
{
    public sealed record WriteBlocksBody(long ExpectedVersion, IReadOnlyList<BlockOp> Ops);

    public sealed record SetPropertiesBody(long ExpectedVersion, string? Title, IReadOnlyDictionary<string, JsonNode?>? Properties);

    public sealed record QueryBody(IReadOnlyList<FilterSpec>? Filter, IReadOnlyList<SortSpec>? Sort, IReadOnlyList<string>? Columns, string? This);

    public sealed record InstantiateBody(string Title, IReadOnlyDictionary<string, string>? Inputs, IReadOnlyDictionary<string, JsonNode?>? Properties);

    public static void MapStoreApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api");

        api.MapGet("/docs", async (IRepository<Document> docs) =>
            (await docs.ListAsync()).OrderBy(d => d.Key).Select(DocumentRef.Of));
        api.MapGet("/docs/{key}", (string key, ISender s, CancellationToken ct) => Send(s, new GetDocumentCommand(key), ct));
        api.MapPost("/docs", (CreateDocumentCommand body, ISender s, CancellationToken ct) => Send(s, body, ct));
        api.MapPatch("/docs/{key}/blocks", (string key, WriteBlocksBody body, ISender s, CancellationToken ct) =>
            Send(s, new WriteBlocksCommand(key, body.ExpectedVersion, body.Ops), ct));
        api.MapPatch("/docs/{key}/properties", (string key, SetPropertiesBody body, ISender s, CancellationToken ct) =>
            Send(s, new SetPropertiesCommand(key, body.ExpectedVersion, body.Title, body.Properties), ct));

        api.MapPost("/collections", (DefineCollectionCommand body, ISender s, CancellationToken ct) => Send(s, body, ct));
        api.MapPost("/collections/{key}/query", (string key, QueryBody body, ISender s, CancellationToken ct) =>
            Send(s, new QueryRowsCommand(key, body.Filter ?? [], body.Sort ?? [], body.Columns, body.This), ct));

        api.MapPost("/templates", (DefineTemplateCommand body, ISender s, CancellationToken ct) => Send(s, body, ct));
        api.MapPost("/templates/{key}/instantiate", (string key, InstantiateBody body, ISender s, CancellationToken ct) =>
            Send(s, new InstantiateCommand(key, body.Title, body.Inputs, body.Properties), ct));

        api.MapGet("/changes", (ChangeLog log) => log.Recent);
        api.MapGet("/types", (BlockTypeRegistry blocks, PropertyTypeRegistry props, IEnumerable<ITemplateFunction> functions) => new
        {
            blocks = blocks.Names.Order(),
            properties = props.Names.Order(),
            templateFunctions = functions.Select(f => f.Name).Order(),
        });
    }

    private static async Task<IResult> Send<T>(ISender sender, ICommand<T> command, CancellationToken ct)
    {
        var result = await sender.SendAsync(command, ct);
        if (result.IsSuccess)
        {
            return Results.Ok(result.Value);
        }

        var status = result.Error!.Code switch
        {
            "not_found" => StatusCodes.Status404NotFound,
            "conflict" => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest,
        };
        return Results.Json(result.Error, statusCode: status);
    }
}
