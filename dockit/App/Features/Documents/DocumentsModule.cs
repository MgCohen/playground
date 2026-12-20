namespace DocKit.Features.Documents;

using DocKit.Features.Documents.Domain;
using DocKit.Features.Documents.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Vsa.Infrastructure;

public sealed class DocumentsModule : Module {
    protected override void Configure(IServiceCollection services) {
        services.AddScoped<LibraryView>().AddScoped<ILibrary>(p => p.GetRequiredService<LibraryView>());
        services.AddSingleton<DocumentFolder>().AddSingleton<IndexDb>();
        services.AddScoped<IRepository<Document, string>, DocumentRepository>();
        services.AddScoped<SchemaCompiler>().AddScoped<ISchemaCheck, SchemaChecker>();
        services.AddSingleton<IRenders, Mustache>();
        services.AddScoped<IndexWriter>().AddScoped<Rollups>().AddScoped<SqliteIndex>();
        services.AddScoped<IndexQueries>().AddScoped<IDocs, DocLookup>();
        services.AddScoped<DocReader>().AddScoped<Tokens>().AddScoped<Resolver>();
        services.AddScoped<PropValues>().AddScoped<SlotWriter>().AddScoped<DocumentEditor>();
        services.AddScoped<HumanOutput>().AddScoped<AgentOutput>();
    }
}
