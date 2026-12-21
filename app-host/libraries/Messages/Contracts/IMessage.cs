namespace Messages.Contracts;

public interface IMessage;

public interface IMessage<TResponse> : IMessage;
