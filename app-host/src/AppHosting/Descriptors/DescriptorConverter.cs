namespace AppHosting;

using Microsoft.Extensions.DependencyInjection;

// The default converter: the operations of all descriptors, plus each message type that has a handler.
// An app replaces it with its own IOperationConverter (for example the VSA RequestConverter).
sealed class DescriptorConverter : IOperationConverter, IOperationCatalog {
    readonly Dictionary<string, BoundOperation> byName = new(StringComparer.OrdinalIgnoreCase);
    readonly IServiceProviderIsService? isService;

    public DescriptorConverter(IEnumerable<IOperationSource> sources, IServiceProvider services) {
        isService = services.GetService<IServiceProviderIsService>();
        var set = new OperationSet();
        foreach (var source in sources) {
            source.Describe(set);
        }
        foreach (var entry in set.Entries) {
            byName[entry.Name] = BoundOperation.Of(entry, isService);
        }
        Operations = [.. byName.Values.Select(b => b.Info).OrderBy(i => i.Name, StringComparer.Ordinal)];
    }

    public IReadOnlyCollection<string> Names => byName.Keys;

    public IReadOnlyList<OperationInfo> Operations { get; }

    public bool Accepts(Type message) =>
        message == typeof(OperationCall) || (isService is not null && message.GetInterfaces()
            .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IMessage<>))
            .Any(i => isService.IsService(typeof(IHandler<,>).MakeGenericType(message, i.GetGenericArguments()[0]))));

    public Result<object> Convert(Operation operation) {
        var name = OperationNames.Find(Names, operation.Name);
        if (name.Error is { } error) {
            return error;
        }
        return byName[name.Value].Bind(operation);
    }
}
