namespace AppHosting;

using System.ComponentModel;
using System.Reflection;
using Serialization;
using TypeScan;

// The converter of the message integration: each ICommand type of the type scan that has a handler is an operation.
// The serializer finds the type by its key ("group/name") and binds the values from JSON. So the command type is the
// one definition of the operation for all hosts: no route, command or tool class next to it.
// A command that a gateway accepts belongs to the gateway, so this converter skips it: each command has one owner.
sealed class MessageConverter(ISerializer serializer, TypesOf types, Pipelines pipelines, IEnumerable<GatewayConverter> gateways)
    : IOperationConverter {
    readonly IReadOnlyList<GatewayConverter> gateways = [.. gateways];
    readonly Lazy<IReadOnlyList<OperationInfo>> operations = new(() => [.. types.Declared
        .Where(type => Accepts(type, pipelines) && !gateways.Any(g => g.Accepts(type)))
        .Select(type => InfoOf(type, types))
        .OrderBy(info => info.Name, StringComparer.Ordinal)]);

    public IReadOnlyList<OperationInfo> Operations => operations.Value;

    public bool Accepts(Type message) => Accepts(message, pipelines) && !gateways.Any(g => g.Accepts(message));

    public void CheckStart() => pipelines.CheckStart();

    public Result<object> Convert(Operation operation) {
        var read = serializer.FromJson<ICommand>(new Serialized(operation.Name, OperationJson.Node(operation.Values)));
        if (read.Error is { } error) {
            return error;
        }
        return (object)read.Value;
    }

    static bool Accepts(Type type, Pipelines pipelines) =>
        typeof(ICommand).IsAssignableFrom(type) && !type.IsAbstract && pipelines.Handles(type);

    static OperationInfo InfoOf(Type type, TypesOf types) {
        var key = TypeKeys.Of(type, typeof(ICommand), types)[0];
        return new OperationInfo(key, type.GetCustomAttribute<DescriptionAttribute>()?.Description, ParametersOf(type), ResultOf(type),
            EffectOf(type));
    }

    // The values of a command: the parameters of its one public constructor, else its public settable properties.
    static IReadOnlyList<OperationParameter> ParametersOf(Type type) {
        var constructors = type.GetConstructors();
        if (constructors.Length == 1 && constructors[0].GetParameters() is { Length: > 0 } parameters) {
            return [.. parameters.Select(p => new OperationParameter(p.Name!, p.ParameterType, !p.HasDefaultValue && !IsNullable(p),
                p.GetCustomAttribute<DescriptionAttribute>()?.Description ?? PropertyDescription(type, p.Name!)))];
        }
        return [.. type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanWrite)
            .Select(p => new OperationParameter(p.Name, p.PropertyType, false, p.GetCustomAttribute<DescriptionAttribute>()?.Description))];
    }

    static string? PropertyDescription(Type type, string name) =>
        type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase)
            ?.GetCustomAttribute<DescriptionAttribute>()?.Description;

    // The static Effect of a command, as VSA has it. Without one, the command writes.
    static Effect EffectOf(Type type) =>
        type.GetProperty("Effect", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null) is Effect effect
            ? effect
            : Effect.Write;

    static Type ResultOf(Type type) => type.GetInterfaces()
        .FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IMessage<>))
        ?.GetGenericArguments()[0] ?? typeof(Unit);

    static bool IsNullable(ParameterInfo parameter) =>
        Nullable.GetUnderlyingType(parameter.ParameterType) is not null
        || (!parameter.ParameterType.IsValueType && new NullabilityInfoContext().Create(parameter).WriteState == NullabilityState.Nullable);
}
