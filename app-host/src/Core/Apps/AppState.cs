namespace AppHosting;

using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;

public enum AppState {
    Stopped,
    Starting,
    Running,
    Stopping,
}
