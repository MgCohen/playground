namespace Messages.Handlers;

using TypeScan;
using Messages.Contracts;

static class MessageTypes {
    static readonly Type[] stageContracts =
        [typeof(IHandler<>), typeof(IHandler<,>), typeof(Validator<>), typeof(BeforeHook<>), typeof(AfterHook<>)];

    internal static bool IsHandler(Type type) => HandlerContracts(type).Length > 0;

    internal static IEnumerable<Type> HandlersIn(TypesOf types) =>
        types.Of(typeof(IHandler))
            .Select(found => found.Implementation)
            .Where(IsHandler)
            .OrderBy(type => type.IsGenericTypeDefinition ? 2 : type.IsConstructedGenericType ? 1 : 0);

    internal static IEnumerable<Type> MessagesIn(TypesOf types) =>
        types.Of(typeof(IMessage))
            .Select(found => found.Implementation)
            .Where(type => type is { IsClass: true, IsGenericType: false } && types.Scope.InNamespaces(type));

    internal static IReadOnlyList<Type> OfHandler(Type handler) {
        var contracts = HandlerContracts(handler);
        if (contracts.Length == 0) {
            throw NotAHandler(handler);
        }
        foreach (var reacted in contracts.Where(IsReaction).Select(i => i.GetGenericArguments()[0])) {
            if (contracts.Any(i => IsResponder(i) && i.GetGenericArguments()[0] == reacted)) {
                throw new InvalidOperationException(
                    $"{handler.FullName} is a reaction and a responder of {reacted.Name}. "
                    + $"Implement IHandler<{reacted.Name}> or IHandler<{reacted.Name}, TResponse>, not both.");
            }
        }
        return [.. contracts.Select(i => i.GetGenericArguments()[0]).Distinct()];
    }

    internal static bool IsResponderOf(RouteHandler handler) =>
        ResponseOfHandler(handler.Handler, handler.Message) is not null;

    internal static Type? ResponseOfHandler(Type handler, Type message) {
        var contracts = HandlerContracts(handler).Where(i => i.GetGenericArguments()[0] == message).ToList();
        return contracts.Count > 0
            ? contracts.Find(IsResponder)?.GetGenericArguments()[1]
            : throw new InvalidOperationException($"{handler.FullName} does not implement IHandler<{message.Name}>.");
    }

    internal static bool Reaches(Type from, Type to) {
        if (from == to) {
            return true;
        }
        if (!to.IsGenericTypeDefinition) {
            return from.ContainsGenericParameters ? Lineage(from).Contains(to) : to.IsAssignableFrom(from);
        }
        return Lineage(from).Any(t => t.IsGenericType && t.GetGenericTypeDefinition() == to);
    }

    internal static bool IsMessage(Type type) => Reaches(type, typeof(IMessage<>)) || Reaches(type, typeof(IMessage));

    internal static Type? ResponseOf(Type message) {
        var responses = Lineage(message)
            .Where(t => t.IsGenericType && t.GetGenericTypeDefinition() == typeof(IMessage<>))
            .Select(t => t.GetGenericArguments()[0])
            .Distinct()
            .ToList();
        return responses.Count switch {
            1 => responses[0],
            0 => null,
            _ => throw new InvalidOperationException(
                $"{message.FullName} is a message with {responses.Count} responses: "
                + string.Join(", ", responses.Select(r => r.Name)) + ". A message implements IMessage<TResponse> one time."),
        };
    }

    internal static bool DerivesFrom(Type type, Type baseType) =>
        baseType.IsAssignableFrom(type)
        || ClosedBase.OfSelfOrBase(type, baseType) is not null
        || (baseType.IsInterface && ClosedBase.InterfaceOf(type, baseType) is not null);

    internal static bool Applies(Type part, Type message) => part.IsAssignableFrom(message);

    static bool IsNarrower(Type message, Type than) => message != than && Reaches(message, than);

    internal static List<T> Narrowest<T>(IReadOnlyList<T> items, Func<T, Type> messageOf) =>
        [.. items.Where(item => !items.Any(other => IsNarrower(messageOf(other), messageOf(item))))];

    internal static int Nearness(Type message, IEnumerable<Type> others) => others.Count(other => IsNarrower(message, other));

    internal static List<T> NearestFirst<T>(IEnumerable<T> items, Func<T, Type> messageOf) {
        var list = items.ToList();
        return [.. list.OrderByDescending(item => Nearness(messageOf(item), list.Select(messageOf)))];
    }

    internal static List<T> NearestOwners<T>(IReadOnlyList<T> owners, Func<T, Type> messageOf) {
        var nearest = Narrowest(owners, messageOf);
        List<T> classes = [.. nearest.Where(owner => !messageOf(owner).IsInterface)];
        return nearest.Count > 1 && classes.Count > 0 ? classes : nearest;
    }

    internal static List<RouteHandler> NearestResponders(IReadOnlyList<RouteHandler> responders) =>
        [.. Narrowest(responders, r => r.Message).GroupBy(r => r.Handler).Select(g => g.First())];

    internal static IEnumerable<T> NearestPerDefinition<T>(
        IEnumerable<T> nearestFirst, Func<T, Type> typeOf, Func<T, Type> messageOf) =>
        nearestFirst
            .GroupBy(item => DefinitionOf(typeOf(item)))
            .SelectMany(group => Narrowest(group.ToList(), messageOf))
            .GroupBy(typeOf)
            .Select(group => group.First());

    internal static IEnumerable<string> CloseFailures(Type open, Type pattern, Type message) =>
        OpenGenerics.ArgumentShapesOf(pattern, message)
            .Select(shape => OpenGenerics.Arguments(open, pattern, shape) is { } arguments
                && OpenGenerics.Unmet(open, arguments) is { } unmet
                    ? $"{OpenGenerics.NameOf(open)} cannot close for {message.Name}: {unmet}."
                    : null)
            .OfType<string>();

    internal static bool ClosesFromMessage(Type open, IEnumerable<Type> patterns) =>
        patterns.Any(pattern => OpenGenerics.UsesEachParameter(open, pattern));

    // Each open behaviour that the scan finds, in each namespace. The kernel skips the same set.
    internal static IEnumerable<string> UnclosedErrors(TypesOf types) {
        List<Type> found = [.. types.Of(typeof(IBehaviour)).Select(f => f.Implementation)];
        var closed = new HashSet<Type>(found.Where(t => t.IsConstructedGenericType).Select(t => t.GetGenericTypeDefinition()));
        return found
            .Where(t => t.IsGenericTypeDefinition && !closed.Contains(t) && !ClosesFromMessage(t, MessagePatternsOf(t)))
            .Distinct()
            .Select(open => $"{OpenGenerics.NameOf(open)} has no type argument. "
                + $"Mark a type that meets the constraints of {string.Join(", ", open.GetGenericArguments().Select(p => p.Name))} "
                + "with [AutoClose], or remove the AddTypesOf call of its base.");
    }

    static IEnumerable<Type> MessagePatternsOf(Type open) =>
        OpenGenerics.Implemented(open)
            .Where(c => c.IsGenericType && stageContracts.Contains(c.GetGenericTypeDefinition()))
            .Select(c => c.GetGenericArguments()[0]);

    internal static void CheckOpenHandler(Type open) {
        if (!ClosesFromMessage(open, OfHandler(open))) {
            throw new InvalidOperationException(
                $"{OpenGenerics.NameOf(open)} cannot close from a message: its message type does not use "
                + "each of its type parameters. Put each type parameter in the message type, "
                + "or list a closed handler.");
        }
    }

    static Type[] HandlerContracts(Type type) =>
        [.. type.GetInterfaces().Where(i => IsResponder(i) || IsReaction(i))];

    static bool IsResponder(Type contract) => contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IHandler<,>);

    static bool IsReaction(Type contract) => contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IHandler<>);

    static InvalidOperationException NotAHandler(Type type) =>
        new($"{type.FullName} is not a handler. "
            + "A handler implements IHandler<TMessage> or IHandler<TMessage, TResponse>, directly or through a handler base.");

    static IEnumerable<Type> Lineage(Type type) {
        for (var current = type; current is not null; current = current.BaseType) {
            yield return current;
        }
        foreach (var contract in type.GetInterfaces()) {
            yield return contract;
        }
    }

    static Type DefinitionOf(Type type) => type.IsConstructedGenericType ? type.GetGenericTypeDefinition() : type;
}
