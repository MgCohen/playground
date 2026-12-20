using DocKit.Features.Documents.Domain;
using DocKit.Features.Render.Domain;
using DocKit.Plugins.Index;
using DocKit.Plugins.Renders;
using DocKit.Plugins.Schema;
using DocKit.Plugins.Store;
using DocKit.Plugins.Text;
using Microsoft.Extensions.DependencyInjection;

namespace DocKit.Host;

public static class Services
{
    // One provider for one store folder. Each handler class in this assembly gets a registration.
    public static ServiceProvider ForStore(string root)
    {
        var s = new ServiceCollection();
        s.AddSingleton(new StoreFolder(root));
        s.AddSingleton<LibraryFiles>().AddSingleton<DocumentFiles>();
        s.AddSingleton<SchemaCompiler>().AddSingleton<SchemaChecker>();
        s.AddSingleton<IndexDb>().AddSingleton<IndexTables>().AddSingleton<IndexWriter>().AddSingleton<Rollups>()
         .AddSingleton<Freshness>().AddSingleton<SqliteIndex>().AddSingleton<IndexQueries>().AddSingleton<IDocs, DocLookup>();
        s.AddSingleton<Tokens>().AddSingleton<Resolver>().AddSingleton<Mustache>();
        s.AddSingleton<PropValues>().AddSingleton<SlotWriter>().AddSingleton<HumanOutput>().AddSingleton<AgentOutput>();
        s.AddSingleton<Bus>();

        foreach (var type in typeof(Services).Assembly.GetTypes().Where(t => t is { IsClass: true, IsAbstract: false }))
            foreach (var i in type.GetInterfaces().Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IHandler<,>)))
                s.AddTransient(i, type);

        var provider = s.BuildServiceProvider();
        provider.GetRequiredService<SqliteIndex>(); // Checks the index at start, and rebuilds it if it is stale.
        return provider;
    }
}
