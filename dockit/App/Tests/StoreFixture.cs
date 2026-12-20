using System.Text.Json.Nodes;
using DocKit.Features.Documents.Slices.NewDocument;
using DocKit.Features.Documents.Slices.SaveDocument;
using DocKit.Features.Render.Slices.RenderDocument;
using DocKit.Features.Render.Domain;
using DocKit.Host;
using DocKit.Plugins.Store;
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


    protected string Render(string doc, string format = "md") => Bus.Send(new RenderDocumentRequest(doc, format)).Content;

    protected AgentDoc Sheet(string doc) =>
        System.Text.Json.JsonSerializer.Deserialize<AgentDoc>(Render(doc, "agent"), JsonText.Options)!;

    protected SaveDocumentResponse Save(string doc, string json) => Bus.Send(SaveDocumentInput.Parse(doc, json));

    protected string NewBrief(string title, string project = "DocKit", double effort = 1) =>
        Bus.Send(new NewDocumentRequest("concept-brief", title, "dump", new() { ["Project"] = [project], ["Effort"] = [effort.ToString()] })).Id;
}
