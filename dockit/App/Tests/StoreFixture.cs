namespace DocKit.Tests;

using DocKit.Features.Documents.Slices.NewDocument;
using DocKit.Features.Documents.Slices.SaveDocument;
using DocKit.Features.Render.Domain.Shared;
using DocKit.Features.Render.Slices.FillSheet;
using DocKit.Features.Render.Slices.RenderDocument;
using DocKit.Plugins.Store.Domain;
using DocKit.Plugins.Store.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Vsa.Contracts.Requests;
using Umpire.Vsa.Testing.Unit;

public abstract class StoreFixture : VsaUnitTest {
    protected string Root { get; private set; } = "";

    [SetUp]
    public void CopyStore() {
        Root = Path.Combine(Path.GetTempPath(), "dockit-test-" + Guid.NewGuid().ToString("N"));
        var source = Path.Combine(TestContext.CurrentContext.TestDirectory, "store");
        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories)) {
            var target = Path.Combine(Root, Path.GetRelativePath(source, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target);
        }
    }

    [TearDown]
    public void DeleteStore() {
        DisposeServices();
        Directory.Delete(Root, true);
    }

    protected override void Configure(IServiceCollection services) =>
        services.AddSingleton(_ => new StoreFolder(Root));

    protected void Restart() {
        DisposeServices();
        CreateServices();
    }

    protected T Send<T>(IRequest<T> request) where T : IResponse {
        var result = Handle(request).GetAwaiter().GetResult();
        return result.Error is { } error ? throw new DocKitException(error.Message) : result.Value;
    }

    protected string Render(string doc, string format = "md") => Send(new RenderDocumentRequest(doc, format)).Content;

    protected AgentDoc Sheet(string doc) => Send(new FillSheetRequest(doc)).Sheet;

    protected SaveDocumentResponse Save(string doc, string json) => Send(new SaveDocumentRequest(doc, json));

    protected string NewBrief(string title, string project = "DocKit", double effort = 1) =>
        Send(new NewDocumentRequest("concept-brief", title, "dump", $"Project={project}; Effort={effort}")).Id;
}
