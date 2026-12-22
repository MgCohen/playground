namespace Messages.Handlers;

using Messages.Contracts;

public sealed class InlineRunner : IRunner {
    public Task RunAsync(Envelope envelope, Func<Envelope, Task> run) => run(envelope);
}
