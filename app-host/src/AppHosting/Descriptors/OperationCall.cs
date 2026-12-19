namespace AppHosting;

using System.Reflection;
using System.Runtime.ExceptionServices;
using Microsoft.Extensions.DependencyInjection;

// The message of a descriptor operation: the bound plan and its values. It goes through the bus like any message,
// so the pipeline stages run on it.
public sealed class OperationCall : IMessage<object?> {
    internal OperationCall(BoundOperation operation, object?[] arguments) {
        Operation = operation;
        Arguments = arguments;
    }

    public string Name => Operation.Info.Name;

    // The bound operation values by parameter name: what a validation stage reads.
    public IReadOnlyDictionary<string, object?> Values => Operation.Slots
        .Select((slot, i) => (slot, i))
        .Where(pair => pair.slot.Value is not null)
        .ToDictionary(pair => pair.slot.Value!.Name, pair => Arguments[pair.i], StringComparer.OrdinalIgnoreCase);

    internal BoundOperation Operation { get; }

    internal object?[] Arguments { get; }
}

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
            if (!ValueBinder.IsSimple(parameter.ParameterType) && isService?.IsService(parameter.ParameterType) == true) {
                return new Slot(SlotKind.Service, parameter, null);
            }
            var required = !parameter.HasDefaultValue && !IsNullable(parameter);
            return new Slot(SlotKind.Value, parameter,
                new OperationParameter(parameter.Name!, parameter.ParameterType, required, OperationEntry.DescriptionOf(parameter)));
        }).ToList();
        var info = new OperationInfo(entry.Name, entry.Description,
            [.. slots.Where(s => s.Value is not null).Select(s => s.Value!)], ResultOf(entry.Method.ReturnType));
        return new BoundOperation(entry, slots, info);
    }

    public Result<object> Bind(Operation operation) {
        var arguments = new object?[Slots.Count];
        for (var i = 0; i < Slots.Count; i++) {
            if (Slots[i].Value is not { } value) {
                continue;
            }
            var bound = ValueBinder.Bind(value, operation.Values, Slots[i].Parameter.HasDefaultValue ? Slots[i].Parameter.DefaultValue : null);
            if (bound.Error is { } error) {
                return error;
            }
            arguments[i] = bound.Value;
        }
        return new OperationCall(this, arguments);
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

sealed class OperationCallHandler : IHandler<OperationCall, object?> {
    public async Task<Result<object?>> HandleAsync(IEnvelope<OperationCall> envelope) =>
        await envelope.Message.Operation.InvokeAsync(envelope.Message.Arguments, envelope.Services, envelope.Cancellation).ConfigureAwait(false);
}
