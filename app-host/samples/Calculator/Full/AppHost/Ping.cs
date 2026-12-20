namespace Calculator.Full;

using AppHosting;
using Calculator.Core;

// A typed message and its handler, for code that holds the app (for example a Unity shell).
public sealed record Ping(string Name) : IMessage<string>;

public sealed class PingHandler : IHandler<Ping, string> {
    public Task<Result<string>> HandleAsync(IEnvelope<Ping> envelope) =>
        Task.FromResult<Result<string>>($"pong {envelope.Message.Name}");
}
