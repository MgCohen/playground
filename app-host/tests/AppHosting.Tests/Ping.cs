namespace AppHosting.Tests;

using System.ComponentModel;

// A command of the message integration, as a VSA app has it: one type for all hosts and for the local send.
// The type scan finds the handler. Only tests use it.
[Description("Answers with pong and the name.")]
public sealed record Ping(string Name) : ICommand<Pong>;

public sealed record Pong(string Text) : IResponse;

public sealed class PingHandler : IHandler<Ping, Pong> {
    public TriggerScope? Scope => null;

    public int Priority => 0;

    public Task<Result<Pong>> HandleAsync(IEnvelope<Ping> envelope) =>
        Task.FromResult<Result<Pong>>(new Pong($"pong {envelope.Message.Name}"));
}
