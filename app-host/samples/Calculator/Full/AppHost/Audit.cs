namespace Calculator.Full;

using AppHosting;
using Microsoft.Extensions.DependencyInjection;

// A pipeline stage that the entry adds through the builder: it keeps the name of each call.
public sealed class Audit : IAfterCall {
    readonly object gate = new();
    readonly List<string> calls = [];

    public IReadOnlyList<string> Calls {
        get {
            lock (gate) {
                return [.. calls];
            }
        }
    }

    public ValueTask AfterAsync(Envelope envelope, IMessageResult result) {
        var name = envelope.Message is OperationCall call ? call.Name : envelope.Message.GetType().Name;
        lock (gate) {
            calls.Add(name);
        }
        return ValueTask.CompletedTask;
    }
}

public static class AuditServices {
    // Registers the stage and the operation "audit/calls".
    public static IServiceCollection AddAudit(this IServiceCollection services) {
        services.AddSingleton<Audit>();
        services.AddSingleton<IAfterCall>(provider => provider.GetRequiredService<Audit>());
        services.AddSingleton<IOperationSource>(new AuditOperations());
        return services;
    }

    sealed class AuditOperations : IOperationSource {
        public void Describe(OperationSet set) => set.Add("audit/calls", "Lists the calls so far.", (Audit audit) => audit.Calls);
    }
}
