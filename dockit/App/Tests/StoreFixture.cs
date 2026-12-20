namespace DocKit.Tests;

using DocKit.Plugins.Cli.Domain;
using DocKit.Plugins.Cli.Infrastructure;
using DocKit.Features.Documents.Slices.NewDocument;
using DocKit.Features.Documents.Slices.SaveDocument;
using DocKit.Features.Documents.Domain.Shared;
using DocKit.Features.Library.Domain.Shared;
using DocKit.Features.Documents.Slices.FillSheet;
using DocKit.Features.Documents.Slices.RenderDocument;
using DocKit.Features.Documents.Domain;
using DocKit.Features.Documents.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Vsa.Contracts.Requests;
using Umpire.Vsa.Infrastructure;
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

    protected override void Configure(IServiceCollection services) {
        services.AddSingleton(_ => new StoreFolder(Root));
        services.AddScoped<IRepository<Document, string>, DocumentRepository>();
    }

    protected void Restart() {
        DisposeServices();
        CreateServices();
    }

    protected T Send<T>(IRequest<T> request) where T : IResponse {
        var result = Handle(request).GetAwaiter().GetResult();
        return result.Error is { } error ? throw new DocKitException(error.Message) : result.Value;
    }

    protected string Render(string doc, string format = "md") => Send(new RenderDocumentRequest(doc, format)).Content;

    protected Document? Load(string id) => new DocumentFolder(new StoreFolder(Root)).Load(id);

    protected AgentDoc Sheet(string doc) => Send(new FillSheetRequest(doc)).Sheet;

    protected SaveDocumentResponse Save(string doc, string json) => Send(new SaveDocumentRequest(doc, json));

    protected string NewBrief(string title, string project = "DocKit", double effort = 1) =>
        Send(new NewDocumentRequest("concept-brief", title, "dump",
            $$"""{ "props.Project": "{{project}}", "props.Effort": {{effort}} }""")).Id;
}
