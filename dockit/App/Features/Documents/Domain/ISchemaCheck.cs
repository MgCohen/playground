namespace DocKit.Features.Documents.Domain;

using System.Text.Json.Nodes;

public interface ISchemaCheck {
    List<string> Check(string blockId, JsonNode? data);
}
