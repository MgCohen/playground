namespace AppHosting.Tests;

using AppHosting;

// A typed message and its handler, for tests of code that holds the app. Only tests use it.
public sealed record Ping(string Name) : IMessage<string>;

public sealed class PingHandler : IHandler<Ping, string> {
    public Task<Result<string>> HandleAsync(IEnvelope<Ping> envelope) =>
        Task.FromResult<Result<string>>($"pong {envelope.Message.Name}");
}
