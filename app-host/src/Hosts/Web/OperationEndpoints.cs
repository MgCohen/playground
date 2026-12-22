namespace AppHosting.Hosts;

using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

// GET {prefix} lists the operations with their input schema.
// GET or POST {prefix}/{group}/{name} runs one operation: the query and the JSON body give the values.
// Each request runs in the request scope of ASP.NET Core.
static class OperationEndpoints {
    public static void Map(WebApplication web, string prefix, IOperationChannel channel) {
        web.MapGet(prefix, () => Results.Json(new JsonArray([.. channel.Operations.Select(o => (JsonNode)OperationJson.Describe(o))])));
        web.MapMethods(prefix + "/{**name}", [HttpMethods.Get, HttpMethods.Post],
            (HttpContext http, string name) => RunAsync(http, name, channel));
    }

    static async Task<IResult> RunAsync(HttpContext http, string name, IOperationChannel channel) {
        Dictionary<string, string?> values;
        try {
            values = await ValuesAsync(http.Request, http.RequestAborted);
        } catch (JsonException e) {
            return Problem(Errors.Of(Errors.NotValid, $"The body is not a JSON object: {e.Message}"));
        }
        var result = await channel.SendAsync(new Operation(name, values), http.RequestAborted, http.RequestServices);
        return result.Error is { } error ? Problem(error) : Results.Json(OperationJson.Value(result.Value), OperationJson.Options);
    }

    static async Task<Dictionary<string, string?>> ValuesAsync(HttpRequest request, CancellationToken ct) {
        var values = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        if (HttpMethods.IsPost(request.Method) && request.ContentLength != 0) {
            using var body = await JsonDocument.ParseAsync(request.Body, cancellationToken: ct);
            if (body.RootElement.ValueKind != JsonValueKind.Object) {
                throw new JsonException("The body must be a JSON object.");
            }
            values = OperationJson.Values(body.RootElement);
        }
        foreach (var (key, query) in request.Query) {
            values.TryAdd(key, query.ToString());
        }
        return values;
    }

    static IResult Problem(Error error) =>
        Results.Problem(title: error.Code, detail: error.Message, statusCode: Errors.HttpStatus(error));
}
