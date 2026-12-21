namespace Messages.Handlers;

sealed class PublishPlan {
    PublishPlan(IReadOnlyList<LocalRun> runs, string? noHandler, string? tie) {
        Runs = runs;
        NoHandler = noHandler;
        Tie = tie;
    }

    internal IReadOnlyList<LocalRun> Runs { get; }

    internal string? NoHandler { get; }

    internal string? Tie { get; }

    internal static PublishPlan Of(
        Type message, IReadOnlyList<RouteHandler> found, IReadOnlyList<string> closeFailures,
        Func<RouteHandler, Pipeline> ownerOf, IReadOnlyList<Pipeline> created, Pipeline fallback) {
        var chosen = Chosen(message, found, out var tie);
        if (tie is not null) {
            return new([], null, tie);
        }
        var responder = ResponderOf(message, chosen);
        var placed = chosen
            .Select(h => new Placement(ownerOf(h), h))
            .Where(p => p.Pipeline.Definition.Routes(message))
            .ToList();
        if (placed.Exists(p => p.Pipeline != fallback)) {
            placed = [.. placed.Where(p => p.Pipeline != fallback || p.Handler == responder)];
        }
        var hasResponse = MessageTypes.ResponseOf(message) is not null;
        if (placed.Count == 0 || (hasResponse && !placed.Exists(p => p.Handler == responder))) {
            List<RouteHandler> orphans = fallback.Definition.Removed
                ? [.. chosen.Where(h => ownerOf(h) == fallback && (!hasResponse || h == responder))]
                : [];
            return new([], orphans.Count > 0
                ? NoPipelineText(message, orphans)
                : NoHandlerText(message, found, closeFailures), null);
        }
        List<Pipeline> reached = [.. placed.Select(p => p.Pipeline).Distinct()];
        var runs = reached
            .OrderBy(p => p == fallback)
            .ThenByDescending(p => p.Definition.Priority)
            .ThenByDescending(p => MessageTypes.Nearness(p.Message, reached.Select(o => o.Message)))
            .ThenBy(p => IndexOf(created, p))
            .Select(p => new LocalRun(
                p,
                [.. placed.Where(h => h.Pipeline == p).Select(h => h.Handler)],
                placed.Find(h => h.Pipeline == p && h.Handler == responder)?.Handler))
            .ToList();
        return new(runs, null, null);
    }

    internal static RouteHandler? ResponderOf(Type message, IReadOnlyList<RouteHandler> chosen) =>
        MessageTypes.ResponseOf(message) is null ? null : chosen.FirstOrDefault(MessageTypes.IsResponderOf);

    internal static IReadOnlyList<RouteHandler> Chosen(Type message, IReadOnlyList<RouteHandler> found, out string? tie) {
        tie = null;
        if (MessageTypes.ResponseOf(message) is null) {
            return found;
        }
        List<RouteHandler> responders = [.. found.Where(MessageTypes.IsResponderOf)];
        if (responders.Count == 0) {
            return [.. found.Where(h => !MessageTypes.IsResponderOf(h))];
        }
        if (HandlerSource.TieOf(responders, message) is { } text) {
            tie = text;
            return [];
        }
        var nearest = HandlerSource.Nearest(responders, message)[0];
        return [.. found.Where(h => !MessageTypes.IsResponderOf(h) || h == nearest)];
    }

    static string NoPipelineText(Type message, IReadOnlyList<RouteHandler> found) {
        var name = TypeText.Of(message);
        return $"{message.FullName} has the handlers {string.Join(", ", found.Select(h => h.Handler.Name).Distinct())}, "
            + "but no pipeline takes them, and the bus has no default pipeline. "
            + $"Add new PipelineBuilder<{name}>(), or remove services.WithoutDefaultPipeline().";
    }

    internal static string NoHandlerText(Type message, IReadOnlyList<RouteHandler> found, IReadOnlyList<string> closeFailures) {
        if (MessageTypes.ResponseOf(message) is { } response && found.Count > 0 && !found.Any(MessageTypes.IsResponderOf)) {
            return $"{message.FullName} returns {response.Name}, and it has no responder, so its reactions do not run. "
                + $"Add a responder: a class that implements IHandler<{message.Name}, {response.Name}>, "
                + "directly or through a handler base.";
        }
        if (closeFailures.Count > 0) {
            return $"{message.FullName} has no handler. " + string.Join(" ", closeFailures)
                + " Change the message, or change the constraints of the open handler.";
        }
        return $"{message.FullName} has no handler. Add one handler for it: "
            + $"a class that implements IHandler<{message.Name}> or IHandler<{message.Name}, TResponse>, "
            + "directly or through a handler base.";
    }

    static int IndexOf(IReadOnlyList<Pipeline> created, Pipeline pipeline) {
        for (var i = 0; i < created.Count; i++) {
            if (created[i] == pipeline) {
                return i;
            }
        }
        return created.Count;
    }

    sealed record Placement(Pipeline Pipeline, RouteHandler Handler);
}
