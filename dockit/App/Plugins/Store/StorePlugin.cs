namespace DocKit.Plugins.Store;

using DocKit.Plugins.Store.Domain;
using DocKit.Plugins.Store.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Vsa.Composition;

public sealed class StorePlugin : Plugin {
    protected override void Configure(IServiceCollection services) {
        services.AddSingleton(provider => StoreFolder.Of(provider.GetService<HostArguments>()?["store"]));
        services.AddSingleton<LibraryFiles>().AddSingleton<ILibrary>(p => p.GetRequiredService<LibraryFiles>());
        services.AddSingleton<DocumentFiles>();
        services.AddSingleton<SchemaCompiler>().AddSingleton<ISchemaCheck, SchemaChecker>();
        services.AddSingleton<IRenders, Mustache>();
        services.AddSingleton<IndexDb>().AddSingleton<IndexWriter>().AddSingleton<Rollups>();
        services.AddSingleton<SqliteIndex>().AddSingleton<IndexQueries>().AddSingleton<IDocs, DocLookup>();
        services.AddSingleton<Tokens>().AddSingleton<Resolver>();
    }
}
