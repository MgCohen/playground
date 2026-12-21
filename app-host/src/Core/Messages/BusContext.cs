namespace AppHosting;

using System.Collections.Concurrent;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

// The thread of the app scope. If it is set, each publish runs on it (for example the Unity main thread).
public sealed class BusContext {
    public SynchronizationContext? Context { get; set; }
}
