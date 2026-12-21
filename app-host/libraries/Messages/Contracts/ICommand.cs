namespace Messages.Contracts;

public interface ICommand;

public interface ICommand<TResponse> : ICommand, IMessage<TResponse> where TResponse : IResponse;
