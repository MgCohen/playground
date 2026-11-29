using System.Text.Json.Nodes;
using BlockStore.App;
using BlockStore.Features.Documents.Domain;
using BlockStore.Features.Documents.Slices.CreateDocument;
using BlockStore.Features.Documents.Slices.GetDocument;
using BlockStore.Features.Documents.Slices.SetProperties;
using BlockStore.Features.Documents.Slices.WriteBlocks;
using BlockStore.Features.Templates.Slices.Instantiate;
using BlockStore.Plugins.Messages;
using Microsoft.Extensions.DependencyInjection;

namespace BlockStore.Tests;

public sealed class StoreTests
{
    private ISender sender = null!;

    [SetUp]
    public async Task Seed()
    {
        sender = new ServiceCollection().AddBlockStore().BuildServiceProvider().GetRequiredService<ISender>();
        await DemoSeed.RunAsync(sender);
    }

    [Test]
    public async Task View_shows_only_the_rows_of_this_document()
    {
        var spec = await Get("SPEC-1");

        Assert.That(Keys(View(spec, 0)), Is.EqualTo(new[] { "TASK-2", "TASK-3" }), "open tasks, by points descending");
        Assert.That(Keys(View(spec, 1)), Is.EqualTo(new[] { "TASK-1" }), "done tasks");
    }

    [Test]
    public async Task Row_change_shows_at_the_next_read_with_no_write_to_the_page()
    {
        var before = await Get("SPEC-1");
        var task = await Get("TASK-3");

        await Ok(sender.SendAsync(new SetPropertiesCommand("TASK-3", task.Version, "Templates with inputs",
            new Dictionary<string, JsonNode?> { ["Status"] = "Done" })));
        var after = await Get("SPEC-1");

        Assert.That(after.Version, Is.EqualTo(before.Version), "the page did not change");
        Assert.That(Keys(View(after, 1)), Is.EqualTo(new[] { "TASK-3", "TASK-1" }));
    }

    [Test]
    public async Task Mention_shows_the_current_title()
    {
        var task = await Get("TASK-2");
        await Ok(sender.SendAsync(new SetPropertiesCommand("TASK-2", task.Version, "Query rows, sorted")));

        var callout = (await Get("SPEC-1")).Content.Single(b => b.Type == "callout");

        Assert.That(callout.Live!["mentions"]!["TASK-2"]!["title"]!.GetValue<string>(), Is.EqualTo("Query rows, sorted"));
    }

    [Test]
    public async Task Second_page_from_the_template_gets_its_own_views()
    {
        var page = await Ok(sender.SendAsync(new InstantiateCommand("spec", "Second spec", new Dictionary<string, string> { ["owner"] = "Ana" })));
        await Ok(sender.SendAsync(new CreateDocumentCommand("Only for the second spec", "tasks",
            new Dictionary<string, JsonNode?> { ["Status"] = "Todo", ["Points"] = 8, ["Spec"] = new JsonArray(page.Key) })));

        var second = await Get(page.Key);

        Assert.That(second.Key, Is.EqualTo("SPEC-2"));
        Assert.That(second.Properties["Owner"]!.GetValue<string>(), Is.EqualTo("Ana"));
        Assert.That(Keys(View(second, 0)), Is.EqualTo(new[] { "TASK-5" }));
    }

    [Test]
    public async Task Write_with_an_old_version_is_a_conflict()
    {
        var spec = await Get("SPEC-1");
        var op = new BlockOp("insert", Blocks: [DemoSeed.Text("paragraph", "first")]);
        await Ok(sender.SendAsync(new WriteBlocksCommand("SPEC-1", spec.Version, [op])));

        var stale = await sender.SendAsync(new WriteBlocksCommand("SPEC-1", spec.Version, [op]));

        Assert.That(stale.Error?.Code, Is.EqualTo("conflict"));
    }

    [Test]
    public async Task Invalid_values_are_refused()
    {
        var result = await sender.SendAsync(new CreateDocumentCommand("Bad", "tasks",
            new Dictionary<string, JsonNode?> { ["Status"] = "Maybe", ["Points"] = "many" }));

        Assert.That(result.Error?.Code, Is.EqualTo("invalid"));
        Assert.That(result.Error!.Message, Does.Contain("Status").And.Contain("Points"));
    }

    private async Task<DocumentView> Get(string key) => await Ok(sender.SendAsync(new GetDocumentCommand(key)));

    private static JsonNode View(DocumentView doc, int index) => doc.Content.Where(b => b.Type == "view").ElementAt(index).Live!;

    private static string[] Keys(JsonNode view) => view["rows"]!.AsArray().Select(r => r!["key"]!.GetValue<string>()).ToArray();

    private static async Task<T> Ok<T>(Task<Result<T>> call)
    {
        var result = await call;
        Assert.That(result.Error, Is.Null);
        return result.Value;
    }
}
