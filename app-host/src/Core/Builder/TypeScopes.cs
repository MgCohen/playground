namespace AppHosting;

using System.Reflection;
using TypeScan;

// The type scan of an app: the assemblies, and each namespace in them. The message integration and the bus
// find the commands, the handlers and the stages in it.
static class TypeScopes {
    public static TypeScope Of(IEnumerable<Assembly> assemblies) {
        List<Assembly> list = [.. assemblies.Distinct()];
        return new TypeScope(list, list.SelectMany(LoadedTypes.Of).Select(t => t.Namespace).OfType<string>().Distinct(), []);
    }

    // The default: the assembly of the app class and the entry assembly, not the core.
    public static TypeScope Default(Type app) => Of(new[] { app.Assembly, Assembly.GetEntryAssembly() }
        .OfType<Assembly>()
        .Where(a => a != typeof(AppHost).Assembly));
}
