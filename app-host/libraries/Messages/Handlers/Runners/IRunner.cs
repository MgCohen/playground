namespace Messages.Handlers;

using Messages.Contracts;

public interface IRunner {
    Task RunAsync(Envelope envelope, Func<Envelope, Task> run);
}
