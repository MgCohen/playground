namespace Serialization;

using System.Text.Json;
using System.Text.Json.Nodes;

public interface IFormat {
    JsonSerializerOptions ReadOptions { get; }

    JsonSerializerOptions WriteOptions { get; }

    JsonNode Read(object? content);

    object Write(JsonNode? node);
}
