namespace AppHosting;

// The error codes of AppHost, and the one map from an error to an exit code and to an HTTP status.
public static class Errors {
    public const string NotFound = "operation.not_found";
    public const string Ambiguous = "operation.ambiguous";
    public const string NotValid = "operation.not_valid";
    public const string NotExposed = "operation.not_exposed";
    public const string Failed = "operation.failed";
    public const string NoHandler = "message.no_handler";
    public const string NotRunning = "app.not_running";

    public static Error Of(string code, string message) => new(code, message);

    public static int ExitCode(Error error) => error.Code switch {
        NotFound or Ambiguous or NotValid => 2,
        _ => 1,
    };

    public static int HttpStatus(Error error) => error.Code switch {
        NoHandler or Failed => 500,
        NotRunning => 503,
        _ when error.Code.EndsWith(".not_found", StringComparison.Ordinal) => 404,
        _ => 400,
    };
}
