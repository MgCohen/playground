namespace AppHosting;

// A result value that sets the exit code of a console run.
public interface IExitCode {
    int ExitCode { get; }
}
