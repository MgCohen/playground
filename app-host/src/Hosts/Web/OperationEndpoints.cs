namespace AppHosting.Hosts;

using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

// GET {prefix} lists the operations with their input schema.
// {prefix}/{group}/{name} runs one operation: the query and the JSON body give the values. The effect of the
// operation gives the HTTP method: Read is GET, Write is POST, Delete is DELETE. Another method gives 405.
// Each request runs in the request scope of ASP.NET Core.
static class OperationEndpoints {
    public static void Map(WebApplication web, string prefix, IOperationChannel channel) {
        web.MapGet(prefix, () => Results.Json(new JsonArray([.. channel.Operations.Select(o => (JsonNode)OperationJson.Describe(o))])));
        web.MapMethods(prefix + "/{**name}", [HttpMethods.Get, HttpMethods.Post, HttpMethods.Delete],
            (HttpContext http, string name) => RunAsync(http, name, channel));
    }

    static async Task<IResult> RunAsync(HttpContext http, string name, IOperationChannel channel) {
        if (MethodOf(channel, name) is { } expected && !HttpMethods.Equals(http.Request.Method, expected)) {
            http.Response.Headers.Allow = expected;
            return Results.Problem(title: WrongMethod, detail: $"Send '{name}' with {expected}, not {http.Request.Method}.",
                statusCode: StatusCodes.Status405MethodNotAllowed);
        }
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

    const string WrongMethod = "operation.wrong_method";

    // The method of a known operation. An unknown name gets no method here: the routing gives its error.
    static string? MethodOf(IOperationChannel channel, string name) {
        var found = OperationNames.Find(channel.Names, name);
        if (found.Error is not null) {
            return null;
        }
        return channel.Operations.First(o => string.Equals(o.Name, found.Value, StringComparison.OrdinalIgnoreCase)).Effect switch {
            Effect.Read => HttpMethods.Get,
            Effect.Delete => HttpMethods.Delete,
            _ => HttpMethods.Post,
        };
    }

    static IResult Problem(Error error) =>
        Results.Problem(title: error.Code, detail: error.Message, statusCode: Errors.HttpStatus(error));
}
