namespace AppHosting;

using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;

public interface IApp {
    AppState State { get; }

    Task<int> Completion { get; }

    void Stop(int exitCode = 0);

    Task<IMessageResult> SendAsync(object message, CancellationToken ct = default);
}
