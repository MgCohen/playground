namespace Messages.Handlers;

sealed record OwnPlan(IReadOnlyList<RouteHandler> Handlers, RouteHandler? Responder, string? Tie, string? NoHandler);
