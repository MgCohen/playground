namespace Messages.Handlers;

using System.Collections.Concurrent;
using TypeScan;

sealed class HandlerSource {
    readonly Dictionary<Type, List<Type>> closed = [];
    readonly List<Type> open;
    readonly ConcurrentDictionary<Type, IReadOnlyList<RouteHandler>> matches = new();

    internal HandlerSource(IEnumerable<Type> handlers) {
        List<Type> all = [.. handlers.Distinct()];
        foreach (var handler in all.Where(h => !h.IsGenericTypeDefinition)) {
            foreach (var message in MessageTypes.OfHandler(handler)) {
                if (!closed.TryGetValue(message, out var list)) {
                    closed[message] = list = [];
                }
                if (!list.Contains(handler)) {
                    list.Add(handler);
                }
            }
        }
        open = [.. all.Where(h => h.IsGenericTypeDefinition)];
    }

    internal static HandlerSource Empty { get; } = new([]);

    internal bool IsEmpty => closed.Count == 0 && open.Count == 0;

    internal IEnumerable<Type> Closed => closed.Values.SelectMany(h => h).Distinct();

    internal IReadOnlyList<RouteHandler> For(Type message) => matches.GetOrAdd(message, Match);

    internal IReadOnlyList<string> CloseFailures(Type message) => [.. open
        .SelectMany(o => MessageTypes.OfHandler(o)
            .SelectMany(pattern => MessageTypes.CloseFailures(o, pattern, message)))
        .Distinct()];

    internal static string? TieOf(IReadOnlyList<RouteHandler> responders, Type message) {
        var nearest = MessageTypes.NearestResponders(responders);
        return nearest.Count > 1
            ? $"{message.FullName} has two nearest responders: "
                + $"{nearest[0].Handler.FullName} for {nearest[0].Message.Name} "
                + $"and {nearest[1].Handler.FullName} for {nearest[1].Message.Name}. "
                + $"One responder gives the response. Add a responder for {message.Name}, or remove one of them."
            : null;
    }

    internal static IReadOnlyList<RouteHandler> Nearest(IReadOnlyList<RouteHandler> found, Type message) =>
        TieOf(found, message) is { } tie ? throw new InvalidOperationException(tie) : MessageTypes.NearestResponders(found);

    IReadOnlyList<RouteHandler> Match(Type message) {
        var found = closed
            .Where(entry => MessageTypes.Applies(entry.Key, message))
            .SelectMany(entry => entry.Value.Select(h => new RouteHandler(entry.Key, h)))
            .Concat(open
                .SelectMany(o => MessageTypes.OfHandler(o)
                    .SelectMany(pattern => OpenGenerics.ForArgument(o, pattern, message)))
                .Distinct()
                .SelectMany(c => MessageTypes.OfHandler(c)
                    .Where(h => MessageTypes.Applies(h, message))
                    .Select(h => new RouteHandler(h, c))));
        return [.. MessageTypes.NearestPerDefinition(
            MessageTypes.NearestFirst(found, r => r.Message),
            r => r.Handler,
            r => r.Message)];
    }
}
