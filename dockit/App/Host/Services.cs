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
        s.AddSingleton(new FileStore(root));
        s.AddSingleton<SchemaChecker>();
        s.AddSingleton<SqliteIndex>();
        s.AddSingleton<IDocs, DocLookup>();
        s.AddSingleton<Tokens>();
        s.AddSingleton<Resolver>();
        s.AddSingleton<Mustache>();
        s.AddSingleton<Bus>();
        s.AddSingleton<DocumentEdits>();
        s.AddSingleton<HumanOutput>();
        s.AddSingleton<AgentOutput>();

        foreach (var type in typeof(Services).Assembly.GetTypes().Where(t => t is { IsClass: true, IsAbstract: false }))
            foreach (var i in type.GetInterfaces().Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IHandler<,>)))
                s.AddTransient(i, type);

        return s.BuildServiceProvider();
    }
}
