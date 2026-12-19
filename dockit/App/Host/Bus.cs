using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace DocKit.Host;

// A request has one response type. Each slice has one handler for its request.
public interface IRequest<TResponse>;

public interface IHandler<in TRequest, out TResponse> where TRequest : IRequest<TResponse>
{
    TResponse Handle(TRequest request);
}

// An error that the user or the agent can fix. The CLI shows the message, with no stack.
public sealed class DocKitException(string message) : Exception(message);

// Sends each request to the one handler of its type.
public sealed class Bus(IServiceProvider services)
{
    public TResponse Send<TResponse>(IRequest<TResponse> request)
    {
        var type = typeof(IHandler<,>).MakeGenericType(request.GetType(), typeof(TResponse));
        var handler = services.GetRequiredService(type);
        try
        {
            return (TResponse)type.GetMethod("Handle")!.Invoke(handler, [request])!;
        }
        catch (TargetInvocationException e) when (e.InnerException is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw(e.InnerException);
            throw;
        }
    }
}
