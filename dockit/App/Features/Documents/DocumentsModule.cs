namespace DocKit.Features.Documents;

using DocKit.Features.Documents.Domain;
using DocKit.Features.Documents.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Vsa.Infrastructure;

public sealed class DocumentsModule : Module {
    protected override void Configure(IServiceCollection services) {
        services.AddSingleton(provider => StoreFolder.Of(provider.GetService<HostArguments>()?["store"]));
        services.AddSingleton<LibraryFiles>().AddSingleton<ILibrary>(p => p.GetRequiredService<LibraryFiles>());
        services.AddSingleton<DocumentFolder>().AddScoped<IRepository<Document, string>, DocumentRepository>();
        services.AddSingleton<SchemaCompiler>().AddSingleton<ISchemaCheck, SchemaChecker>();
        services.AddSingleton<IRenders, Mustache>();
        services.AddSingleton<IndexDb>().AddSingleton<IndexWriter>().AddSingleton<Rollups>();
        services.AddSingleton<SqliteIndex>().AddSingleton<IndexQueries>().AddSingleton<IDocs, DocLookup>();
        services.AddSingleton<DocReader>().AddSingleton<Tokens>().AddSingleton<Resolver>();
        services.AddSingleton<PropValues>().AddSingleton<SlotWriter>().AddSingleton<DocumentEditor>();
        services.AddSingleton<HumanOutput>().AddSingleton<AgentOutput>();
    }
}
