namespace AppHosting.Hosts;

// Runs one operation from the command line, writes its result, and stops the app with its exit code.
// The words before the first option name the operation ("calc add"); the options are its values.
// "help", "--help" or no words list the operations.
public class ConsoleHost : AppHost {
    readonly HostLoop loop = new();
    readonly ConsoleOutput output;

    public ConsoleHost(TextWriter? output = null, TextWriter? error = null) {
        this.output = new ConsoleOutput(output ?? System.Console.Out, error ?? System.Console.Error);
    }

    // The console host reads its command line when it starts, because the parse needs the operation names.
    protected override void Configure(string[] args) {
    }

    protected override void Start(AppStop stop) {
        var command = ConsoleCommand.Parse(Args, Channel.Names);
        if (command.IsHelp) {
            output.Help(Channel.Operations);
            stop.Request(0);
        } else if (command.Error is { } error) {
            output.Error(error);
            stop.Request(Errors.ExitCode(error));
        } else {
            loop.ListenForSignals(loop.Cancel).Run(ct => RunAsync(command.Operation!, stop, ct));
        }
    }

    protected override void Stop() => loop.Stop();

    protected virtual int ExitCodeOf(IMessageResult result) =>
        result.Error is { } error ? Errors.ExitCode(error) : result.Value is IExitCode code ? code.ExitCode : 0;

    async Task RunAsync(Operation operation, AppStop stop, CancellationToken ct) {
        try {
            var result = await Channel.SendAsync(operation, ct).ConfigureAwait(false);
            await output.ResultAsync(result).ConfigureAwait(false);
            stop.Request(ExitCodeOf(result));
        } catch (OperationCanceledException) when (ct.IsCancellationRequested) {
            stop.Request(130);
        }
    }
}
