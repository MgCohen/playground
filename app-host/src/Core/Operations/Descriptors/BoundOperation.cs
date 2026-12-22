namespace AppHosting;

using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Serialization;

enum SlotKind {
    Value,
    Service,
    Cancel,
}

sealed record Slot(SlotKind Kind, ParameterInfo Parameter, OperationParameter? Value);

// An entry with its parameters sorted into values, services and the cancel token.
sealed class BoundOperation {
    BoundOperation(OperationEntry entry, IReadOnlyList<Slot> slots, OperationInfo info) {
        Entry = entry;
        Slots = slots;
        Info = info;
    }

    public OperationEntry Entry { get; }
    public IReadOnlyList<Slot> Slots { get; }
    public OperationInfo Info { get; }

    public static BoundOperation Of(OperationEntry entry, IServiceProviderIsService? isService) {
        var slots = entry.Method.GetParameters().Select(parameter => {
            if (parameter.ParameterType == typeof(CancellationToken)) {
                return new Slot(SlotKind.Cancel, parameter, null);
            }
            if (!IsSimple(parameter.ParameterType) && isService?.IsService(parameter.ParameterType) == true) {
                return new Slot(SlotKind.Service, parameter, null);
            }
            var required = !parameter.HasDefaultValue && !IsNullable(parameter);
            return new Slot(SlotKind.Value, parameter,
                new OperationParameter(parameter.Name!, parameter.ParameterType, required, OperationEntry.DescriptionOf(parameter)));
        }).ToList();
        var info = new OperationInfo(entry.Name, entry.Description,
            [.. slots.Where(s => s.Value is not null).Select(s => s.Value!)], ResultOf(entry.Method.ReturnType), entry.Effect);
        return new BoundOperation(entry, slots, info);
    }

    // The one binder: the values become a JSON object, and each value binds with the serializer options, as the
    // values of a command do.
    public Result<object> Bind(Operation operation) {
        var values = OperationJson.Node(operation.Values);
        var arguments = new object?[Slots.Count];
        for (var i = 0; i < Slots.Count; i++) {
            if (Slots[i].Value is not { } value) {
                continue;
            }
            var bound = BindValue(value, values, Slots[i].Parameter);
            if (bound.Error is { } error) {
                return error;
            }
            arguments[i] = bound.Value;
        }
        return new OperationCall(this, arguments);
    }

    static Result<object?> BindValue(OperationParameter value, JsonObject values, ParameterInfo parameter) {
        var found = values.FirstOrDefault(pair => string.Equals(pair.Key, value.Name, StringComparison.OrdinalIgnoreCase));
        if (found.Key is null) {
            if (value.Required) {
                return Errors.Of(Errors.NotValid, $"The operation needs the value '{value.Name}'.");
            }
            return parameter.HasDefaultValue ? parameter.DefaultValue : null;
        }
        if (found.Value is null) {
            return value.Type.IsValueType && Nullable.GetUnderlyingType(value.Type) is null
                ? Errors.Of(Errors.NotValid, $"The value '{value.Name}' must not be null.")
                : default(Result<object?>);
        }
        try {
            return found.Value.Deserialize(value.Type, ReadOptions);
        } catch (Exception e) when (e is JsonException or NotSupportedException or FormatException or InvalidOperationException) {
            return Errors.Of(Errors.NotValid, $"The value '{value.Name}' is not valid: {e.Message}");
        }
    }

    static readonly JsonSerializerOptions ReadOptions = new JsonFormat().ReadOptions;

    static bool IsSimple(Type type) {
        var target = Nullable.GetUnderlyingType(type) ?? type;
        return target.IsPrimitive || target.IsEnum || target == typeof(string) || target == typeof(decimal)
            || target == typeof(DateTime) || target == typeof(DateTimeOffset) || target == typeof(Guid) || target == typeof(TimeSpan);
    }

    public async Task<object?> InvokeAsync(object?[] values, IServiceProvider services, CancellationToken ct) {
        var arguments = new object?[Slots.Count];
        for (var i = 0; i < Slots.Count; i++) {
            arguments[i] = Slots[i].Kind switch {
                SlotKind.Service => services.GetRequiredService(Slots[i].Parameter.ParameterType),
                SlotKind.Cancel => ct,
                _ => values[i],
            };
        }
        var target = Entry.Service is { } service ? services.GetRequiredService(service) : Entry.Target;
        object? returned;
        try {
            returned = Entry.Method.Invoke(target, arguments);
        } catch (TargetInvocationException e) when (e.InnerException is { } inner) {
            ExceptionDispatchInfo.Capture(inner).Throw();
            throw;
        }
        return await Unwrap(returned).ConfigureAwait(false);
    }

    static async Task<object?> Unwrap(object? returned) {
        switch (returned) {
            case Task task:
                await task.ConfigureAwait(false);
                return task.GetType().IsGenericType ? task.GetType().GetProperty("Result")!.GetValue(task) : null;
            case ValueTask valueTask:
                await valueTask.ConfigureAwait(false);
                return null;
            case not null when returned.GetType() is { IsGenericType: true } type && type.GetGenericTypeDefinition() == typeof(ValueTask<>):
                var asTask = (Task)type.GetMethod(nameof(ValueTask<int>.AsTask))!.Invoke(returned, null)!;
                return await Unwrap(asTask).ConfigureAwait(false);
            default:
                return returned;
        }
    }

    static Type ResultOf(Type returns) =>
        returns == typeof(void) || returns == typeof(Task) || returns == typeof(ValueTask) ? typeof(Unit)
        : returns.IsGenericType && (returns.GetGenericTypeDefinition() == typeof(Task<>) || returns.GetGenericTypeDefinition() == typeof(ValueTask<>))
            ? returns.GetGenericArguments()[0]
        : returns;

    static bool IsNullable(ParameterInfo parameter) =>
        Nullable.GetUnderlyingType(parameter.ParameterType) is not null
        || (!parameter.ParameterType.IsValueType && new NullabilityInfoContext().Create(parameter).WriteState == NullabilityState.Nullable);
}
