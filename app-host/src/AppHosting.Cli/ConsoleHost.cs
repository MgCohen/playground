namespace AppHosting.Hosts.Cli;

using System.Text;
using System.Text.Json;

// Runs one operation from the command line, writes its result, and stops the app with its exit code.
// The words before the first option name the operation ("calc add"); the options are its values.
// "help", "--help" or no words list the operations.
public class ConsoleHost : AppHost {
    readonly CancellationTokenSource cancel = new();
    readonly TextWriter output;
    readonly TextWriter error;
    StopSignals? signals;
    Task? work;

    public ConsoleHost(string[] args, TextWriter? output = null, TextWriter? error = null) : base(args) {
        this.output = output ?? System.Console.Out;
        this.error = error ?? System.Console.Error;
    }

    protected override void Start(AppStop stop) {
        var line = CommandLine.Parse(Args);
        if (line.Words is [] or ["help"] || line.Options.ContainsKey("help")) {
            output.Write(Help());
            stop.Request(0);
            return;
        }
        var name = AppHosting.OperationNames.FromWords(OperationNames, line.Words);
        if (name.Error is { } notFound) {
            error.WriteLine($"{notFound.Code}: {notFound.Message}");
            stop.Request(Errors.ExitCode(notFound));
            return;
        }
        signals = StopSignals.Listen(cancel.Cancel);
        work = Task.Run(() => RunAsync(new Operation(name.Value, line.Options), stop));
    }

    protected override void Stop() {
        signals?.Dispose();
        cancel.Cancel();
        try {
            work?.GetAwaiter().GetResult();
        } catch (OperationCanceledException) {
        }
    }

    protected virtual int ExitCodeOf(IMessageResult result) =>
        result.Error is { } failed ? Errors.ExitCode(failed) : result.Value is IExitCode code ? code.ExitCode : 0;

    async Task RunAsync(Operation operation, AppStop stop) {
        try {
            var result = await SendAsync(operation, cancel.Token).ConfigureAwait(false);
            if (result.Error is { } failed) {
                await error.WriteLineAsync($"{failed.Code}: {failed.Message}").ConfigureAwait(false);
            } else if (Text(result.Value) is { } text) {
                await output.WriteLineAsync(text).ConfigureAwait(false);
            }
            stop.Request(ExitCodeOf(result));
        } catch (OperationCanceledException) when (cancel.IsCancellationRequested) {
            stop.Request(130);
        }
    }

    static string? Text(object? value) => value switch {
        null or Unit => null,
        string text => text,
        _ when value.GetType().IsPrimitive || value is decimal => Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture),
        _ => JsonSerializer.Serialize(value, value.GetType(), new JsonSerializerOptions(OperationJson.Options) { WriteIndented = true }),
    };

    string Help() {
        var text = new StringBuilder("Operations:\n");
        foreach (var operation in Operations) {
            var values = string.Join(" ", operation.Parameters.Select(p =>
                p.Required ? $"--{p.Name} <{p.Type.Name}>" : $"[--{p.Name} <{p.Type.Name}>]"));
            text.Append($"  {AppHosting.OperationNames.Cli(operation.Name)} {values}".TrimEnd());
            text.Append(operation.Description is { } description ? $"\n      {description}\n" : "\n");
        }
        return text.ToString();
    }
}
