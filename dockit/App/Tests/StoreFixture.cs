using System.Text.Json.Nodes;
using DocKit.Features.Documents.Slices.NewDocument;
using DocKit.Features.Documents.Slices.SaveDocument;
using DocKit.Features.Render.Slices.RenderDocument;
using DocKit.Host;
using Microsoft.Extensions.DependencyInjection;

namespace DocKit.Tests;

// Each test gets a copy of the sample store in a temporary folder.
public abstract class StoreFixture
{
    protected string Root = "";
    ServiceProvider? services;

    protected Bus Bus => (services ??= Services.ForStore(Root)).GetRequiredService<Bus>();

    [SetUp]
    public void CopyStore()
    {
        Root = Path.Combine(Path.GetTempPath(), "dockit-test-" + Guid.NewGuid().ToString("N"));
        var source = Path.Combine(TestContext.CurrentContext.TestDirectory, "store");
        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            if (Path.GetFileName(file).StartsWith(".index.db")) continue;
            var target = Path.Combine(Root, Path.GetRelativePath(source, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target);
        }
    }

    [TearDown]
    public void DeleteStore()
    {
        Restart();
        Directory.Delete(Root, true);
    }

    // A new process: new services, new index connection.
    protected void Restart()
    {
        services?.Dispose();
        services = null;
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
    }

    protected static JsonObject Json(string text) => JsonNode.Parse(text)!.AsObject();

    protected string Render(string doc, string format = "md") => Bus.Send(new RenderDocumentRequest(doc, format)).Content;

    protected SaveDocumentResponse Save(string doc, string json)
    {
        var o = Json(json);
        return Bus.Send(new SaveDocumentRequest(doc, o["slots"]?.AsObject(), o["set"]?.AsObject(), o["props"]?.AsObject(), o["title"]?.GetValue<string>()));
    }

    protected string NewBrief(string title, string project = "DocKit", double effort = 1) =>
        Bus.Send(new NewDocumentRequest("concept-brief", title, "dump", Json($$"""{ "Project": "{{project}}", "Effort": {{effort}} }"""))).Id;
}
