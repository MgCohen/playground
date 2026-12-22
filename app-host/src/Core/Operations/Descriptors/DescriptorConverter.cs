namespace AppHosting;

using Microsoft.Extensions.DependencyInjection;

// The converter of the descriptors: descriptors (AddDescriptor, AddOperation) and exposed methods (Expose).
// Each operation becomes an OperationCall message, so the bus stages run on it as on any message.
sealed class DescriptorConverter : IOperationConverter {
    readonly Dictionary<string, BoundOperation> byName = new(StringComparer.OrdinalIgnoreCase);

    public DescriptorConverter(IEnumerable<IOperationSource> sources, IServiceProvider services) {
        var isService = services.GetService<IServiceProviderIsService>();
        var set = new OperationSet();
        foreach (var source in sources) {
            source.Describe(set);
        }
        foreach (var entry in set.Entries) {
            byName[entry.Name] = BoundOperation.Of(entry, isService);
        }
        Operations = [.. byName.Values.Select(b => b.Info).OrderBy(i => i.Name, StringComparer.Ordinal)];
    }

    public IReadOnlyList<OperationInfo> Operations { get; }

    public bool Accepts(Type message) => message == typeof(OperationCall);

    public Result<object> Convert(Operation operation) =>
        byName.TryGetValue(operation.Name, out var bound)
            ? bound.Bind(operation)
            : Errors.Of(Errors.NotFound, $"The descriptors have no operation '{operation.Name}'.");
}
