namespace Messages.Handlers;

sealed record LocalRun(Pipeline Pipeline, IReadOnlyList<RouteHandler> Handlers, RouteHandler? Responder);
