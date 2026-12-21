namespace Messages.Handlers;

using Messages.Contracts;

sealed record ScopeRun(
    Pipeline Pipeline,
    object Message,
    IReadOnlyList<RouteHandler> Handlers,
    RouteHandler? Responder) {
    internal Task<Envelope> RunInAsync(Bus target) =>
        target.InOwnContext(() => Pipeline.RunAsync(
            Message, target.Services, CancellationToken.None, Handlers, Responder));
}
