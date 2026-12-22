namespace AppHosting;

using Microsoft.Extensions.DependencyInjection;
using Serialization;
using TypeScan;

// The gateway to an app that keeps its own container (for example an encapsulated VSA app). The app gives only its
// service provider: the gateway reads the serializer, the type scan and the bus from it. Each handled ICommand of
// that container is an operation, and each send goes to the bus of that container. So the app has no AppHost code.
sealed class GatewayConverter : IOperationConverter, IMessageDispatcher {
    readonly IServiceProvider app;
    readonly MessageConverter commands;

    public GatewayConverter(IServiceProvider app) {
        this.app = app ?? throw new ArgumentNullException(nameof(app));
        commands = new MessageConverter(
            Need<ISerializer>(app), Need<TypesOf>(app), Need<Pipelines>(app));
    }

    public IReadOnlyList<OperationInfo> Operations => commands.Operations;

    public bool Accepts(Type message) => commands.Accepts(message);

    public Result<object> Convert(Operation operation) => commands.Convert(operation);

    public async Task<IMessageResult> DispatchAsync(object message, CancellationToken ct) {
        await using var scope = app.GetRequiredService<IServiceScopeFactory>().CreateAsyncScope();
        return await BusSends.PublishAsync(scope.ServiceProvider, message, ct).ConfigureAwait(false);
    }

    static T Need<T>(IServiceProvider app) where T : notnull =>
        app.GetService<T>() ?? throw new InvalidOperationException(
            $"The gateway needs {typeof(T).Name} in the container of the app. "
            + "Register the type scan (AddTypeScan), the serializer (AddSerializer) and the bus (AddBus) there.");
}
