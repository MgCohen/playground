namespace AppHosting;

using System.Text.Json;
using System.Text.Json.Nodes;

// The JSON forms that the web, pipe and MCP hosts share: values in, results out, and the schema of an operation.
public static class OperationJson {
    public static JsonSerializerOptions Options { get; } = new(JsonSerializerOptions.Web) {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    // A JSON object to operation values: a JSON string gives its text; another value gives its JSON text.
    public static Dictionary<string, string?> Values(JsonElement? values) {
        var result = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        if (values is not { ValueKind: JsonValueKind.Object } body) {
            return result;
        }
        foreach (var property in body.EnumerateObject()) {
            result[property.Name] = property.Value.ValueKind switch {
                JsonValueKind.String => property.Value.GetString(),
                JsonValueKind.Null => null,
                _ => property.Value.GetRawText(),
            };
        }
        return result;
    }

    // Operation values to a JSON object for the serializer: a text that is a JSON object or array is that JSON;
    // each other text stays text (the serializer reads numbers and true/false from text).
    public static JsonObject Node(IReadOnlyDictionary<string, string?> values) {
        var node = new JsonObject();
        foreach (var (key, text) in values) {
            node[key] = text is null ? null
                : text.TrimStart() is ['{', ..] or ['[', ..] && TryParse(text) is { } parsed ? parsed
                : JsonValue.Create(text);
        }
        return node;
    }

    static JsonNode? TryParse(string text) {
        try {
            return JsonNode.Parse(text);
        } catch (JsonException) {
            return null;
        }
    }

    public static JsonNode? Value(object? value) =>
        value is null or Unit ? null : JsonSerializer.SerializeToNode(value, value.GetType(), Options);

    public static JsonObject Error(Error error) => new() { ["code"] = error.Code, ["message"] = error.Message };

    public static JsonObject Schema(OperationInfo operation) {
        var properties = new JsonObject();
        var required = new JsonArray();
        foreach (var parameter in operation.Parameters) {
            var schema = TypeSchema(parameter.Type);
            if (parameter.Description is { } description) {
                schema["description"] = description;
            }
            properties[parameter.Name] = schema;
            if (parameter.Required) {
                required.Add(parameter.Name);
            }
        }
        return new JsonObject { ["type"] = "object", ["properties"] = properties, ["required"] = required };
    }

    public static JsonObject Describe(OperationInfo operation) => new() {
        ["name"] = operation.Name,
        ["description"] = operation.Description,
        ["input"] = Schema(operation),
    };

    static JsonObject TypeSchema(Type type) {
        var target = Nullable.GetUnderlyingType(type) ?? type;
        if (target.IsEnum) {
            return new JsonObject { ["type"] = "string", ["enum"] = new JsonArray([.. Enum.GetNames(target).Select(n => (JsonNode)n)]) };
        }
        var name = Type.GetTypeCode(target) switch {
            TypeCode.Boolean => "boolean",
            TypeCode.Byte or TypeCode.SByte or TypeCode.Int16 or TypeCode.UInt16 or TypeCode.Int32 or TypeCode.UInt32
                or TypeCode.Int64 or TypeCode.UInt64 => "integer",
            TypeCode.Single or TypeCode.Double or TypeCode.Decimal => "number",
            TypeCode.String or TypeCode.Char or TypeCode.DateTime => "string",
            _ when target == typeof(Guid) || target == typeof(DateTimeOffset) || target == typeof(TimeSpan) => "string",
            _ when target.IsArray || (target != typeof(string) && target.GetInterface("IEnumerable`1") is not null) => "array",
            _ => "object",
        };
        return new JsonObject { ["type"] = name };
    }
}
