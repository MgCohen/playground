namespace Messages.Handlers;

using Messages.Contracts;

public interface IAfterCall : IBehaviour {
    Task CallAsync(Envelope envelope);
}
