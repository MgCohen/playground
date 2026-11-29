using System.Text.Json.Nodes;
using BlockStore.Features.Collections.Domain;
using BlockStore.Features.Collections.Slices.DefineCollection;
using BlockStore.Features.Documents.Domain;
using BlockStore.Features.Documents.Slices.CreateDocument;
using BlockStore.Features.Documents.Slices.GetDocument;
using BlockStore.Features.Documents.Slices.WriteBlocks;
using BlockStore.Features.Templates.Slices.DefineTemplate;
using BlockStore.Features.Templates.Slices.Instantiate;
using BlockStore.Plugins.Messages;

namespace BlockStore.App;

/// <summary>Demo data: two collections (specs, tasks), one template (spec), one spec page with live views.</summary>
public static class DemoSeed
{
    public static async Task RunAsync(ISender sender, CancellationToken ct = default)
    {
        await Must(sender.SendAsync(new DefineCollectionCommand("specs", "Specs", "SPEC",
        [
            new("", "Status", "select", new JsonObject { ["options"] = new JsonArray("Draft", "Review", "Done") }),
            new("", "Owner", "text"),
        ]), ct));
        await Must(sender.SendAsync(new DefineCollectionCommand("tasks", "Tasks", "TASK",
        [
            new("", "Status", "select", new JsonObject { ["options"] = new JsonArray("Todo", "Doing", "Done") }),
            new("", "Points", "number"),
            new("", "Spec", "relation", new JsonObject { ["collection"] = "specs" }),
            new("", "Blocked", "checkbox"),
        ]), ct));

        await Must(sender.SendAsync(new DefineTemplateCommand("spec", "Spec", "specs", "{{title}}",
            new Dictionary<string, JsonNode?> { ["Status"] = "Draft", ["Owner"] = "{{input:owner}}" },
            [
                Text("heading_1", "{{title}}"),
                Text("paragraph", "Made on {{today}} by {{input:owner}}."),
                Text("heading_2", "Open tasks"),
                View(new JsonArray(Filter("Spec", "contains", "$this"), Filter("Status", "neq", "Done")), "Points", true),
                Text("heading_2", "Done"),
                View(new JsonArray(Filter("Spec", "contains", "$this"), Filter("Status", "eq", "Done")), "Points", false),
            ]), ct));

        var spec = await Must(sender.SendAsync(new InstantiateCommand("spec", "Block store spike",
            new Dictionary<string, string> { ["owner"] = "Matheus" }), ct));

        await Task("Model blocks and documents", "Done", 3, spec.Key, sender, ct);
        await Task("Query rows with filters", "Doing", 5, spec.Key, sender, ct);
        await Task("Instantiate templates", "Todo", 2, spec.Key, sender, ct);
        await Task("Unrelated work", "Todo", 1, null, sender, ct);

        var view = await Must(sender.SendAsync(new GetDocumentCommand(spec.Key), ct));
        var mention = new BlockInput("callout", new JsonObject
        {
            ["text"] = new JsonArray(
                new JsonObject { ["text"] = "The current focus is " },
                new JsonObject { ["mention"] = "TASK-2" },
                new JsonObject { ["text"] = ". The title above comes from the task at each read.", ["marks"] = new JsonArray("italic") }),
        });
        await Must(sender.SendAsync(new WriteBlocksCommand(spec.Key, view.Version,
            [new BlockOp("insert", After: view.Content[1].Id, Blocks: [mention])]), ct));
    }

    public static BlockInput Text(string type, string text) =>
        new(type, new JsonObject { ["text"] = new JsonArray(new JsonObject { ["text"] = text }) });

    public static JsonObject Filter(string prop, string op, string value) =>
        new() { ["prop"] = prop, ["op"] = op, ["value"] = value };

    private static BlockInput View(JsonArray filter, string sortBy, bool descending) =>
        new("view", new JsonObject
        {
            ["collection"] = "tasks",
            ["filter"] = filter,
            ["sort"] = new JsonArray(new JsonObject { ["prop"] = sortBy, ["descending"] = descending }),
            ["columns"] = new JsonArray("Status", "Points", "Blocked"),
        });

    private static Task<DocumentRef> Task(string title, string status, int points, string? spec, ISender sender, CancellationToken ct)
    {
        var properties = new Dictionary<string, JsonNode?> { ["Status"] = status, ["Points"] = points, ["Blocked"] = false };
        if (spec is not null)
        {
            properties["Spec"] = new JsonArray(spec);
        }

        return Must(sender.SendAsync(new CreateDocumentCommand(title, "tasks", properties), ct));
    }

    private static async Task<T> Must<T>(Task<Result<T>> call)
    {
        var result = await call;
        return result.IsSuccess ? result.Value : throw new InvalidOperationException(result.Error!.ToString());
    }
}
