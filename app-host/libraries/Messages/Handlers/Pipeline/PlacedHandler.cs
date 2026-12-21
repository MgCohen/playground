namespace Messages.Handlers;

using Messages.Contracts;

sealed record PlacedHandler(RouteHandler Route, IHandler? Instance, Exception? Failure) : IBehaviour {
    public TriggerScope? Scope => Instance?.Scope;

    public int Priority => Instance?.Priority ?? 0;

    internal static PlacedHandler Of(RouteHandler route, Envelope envelope) {
        try {
            return new(route, RunBehaviours.Resolve<IHandler>(route.Handler, envelope), null);
        } catch (Exception e) {
            return new(route, null, e);
        }
    }

    internal IHandler Resolved => Failure is null ? Instance! : throw Failure;
}
