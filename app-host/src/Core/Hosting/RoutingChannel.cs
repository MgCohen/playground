namespace AppHosting;

using Microsoft.Extensions.DependencyInjection;

sealed class RoutingChannel(AppHost host) : IOperationChannel {
    public IReadOnlyList<OperationInfo> Operations => host.OperationList();

    public IReadOnlyCollection<string> Names => host.OperationNameList();

    public Task<IMessageResult> SendAsync(object message, CancellationToken ct = default, IServiceProvider? scope = null) =>
        host.RouteAsync(message, ct, scope);
}
