namespace AppHosting.Hosts;

// The command line as one of three things: a request for help, an operation, or an error.
sealed record ConsoleCommand(bool IsHelp, Operation? Operation, Error? Error) {
    public static ConsoleCommand Parse(string[] args, IReadOnlyCollection<string> names) {
        var line = CommandLine.Parse(args);
        if (line.Words is [] or ["help"] || line.Options.ContainsKey("help")) {
            return new ConsoleCommand(true, null, null);
        }
        var name = OperationNames.FromWords(names, line.Words);
        return name.Error is { } error
            ? new ConsoleCommand(false, null, error)
            : new ConsoleCommand(false, new Operation(name.Value, line.Options), null);
    }
}
