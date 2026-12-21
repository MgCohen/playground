namespace AppHosting;

// The error codes of AppHost, and the one map from an error to an exit code and to an HTTP status.
// The codes of the shared libraries come in too: "<base>.not_found" and "<base>.ambiguous" from the serializer,
// "value.not_valid" from a bind, "message.no_handler" and "Fault" from the bus.
public static class Errors {
    public const string NotFound = "operation.not_found";
    public const string Ambiguous = "operation.ambiguous";
    public const string NotValid = "operation.not_valid";
    public const string NotExposed = "operation.not_exposed";
    public const string Failed = "operation.failed";
    public const string NoHandler = "message.no_handler";
    public const string Fault = "Fault";
    public const string NotRunning = "app.not_running";
    const string ValueNotValid = "value.not_valid";

    public static Error Of(string code, string message) => new(code, message);

    public static int ExitCode(Error error) => IsCallerError(error) ? 2 : 1;

    public static int HttpStatus(Error error) => error.Code switch {
        NoHandler or Failed or Fault => 500,
        NotRunning => 503,
        _ when error.Code.EndsWith(".not_found", StringComparison.Ordinal) => 404,
        _ => 400,
    };

    static bool IsCallerError(Error error) =>
        error.Code is NotFound or Ambiguous or NotValid or ValueNotValid
        || error.Code.EndsWith(".not_found", StringComparison.Ordinal)
        || error.Code.EndsWith(".ambiguous", StringComparison.Ordinal);
}
