namespace Messages.Handlers;

using Messages.Contracts;

public interface IBeforeCall : IBehaviour {
    Task<object> CallAsync(Envelope envelope);
}
