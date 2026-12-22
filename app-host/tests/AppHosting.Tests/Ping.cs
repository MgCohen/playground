namespace AppHosting.Tests;

using System.ComponentModel;

// A command of the message integration, as a VSA app has it: one type for all hosts and for the local send.
// The type scan finds the handler. Only tests use it.
[Description("Answers with pong and the name.")]
// A read: the web host maps it to GET, and MCP marks it read only.
public sealed record Ping(string Name) : ICommand<Pong> {
    public static Effect Effect => Effect.Read;
}

public sealed record Pong(string Text) : IResponse;

public sealed class PingHandler : IHandler<Ping, Pong> {
    public TriggerScope? Scope => null;

    public int Priority => 0;

    // The name "boom" throws, for the tests of a failed handler.
    public Task<Result<Pong>> HandleAsync(IEnvelope<Ping> envelope) => envelope.Message.Name == "boom"
        ? throw new InvalidOperationException("boom")
        : Task.FromResult<Result<Pong>>(new Pong($"pong {envelope.Message.Name}"));
}
