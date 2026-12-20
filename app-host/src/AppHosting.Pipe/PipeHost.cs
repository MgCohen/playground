namespace AppHosting.Hosts;

// JSON lines in, JSON lines out (see PipeProtocol). The end of the input stops the app with exit code 0.
public class PipeHost : AppHost {
    readonly HostLoop loop = new();
    readonly TextReader input;
    readonly TextWriter output;

    // The constructor of an entry. The pipe host reads no arguments.
    public PipeHost(string[] args) : this(null, null) {
    }

    public PipeHost(TextReader? input = null, TextWriter? output = null) : base([]) {
        this.input = input ?? System.Console.In;
        this.output = output ?? System.Console.Out;
    }

    protected override void Start(AppStop stop) =>
        loop.ListenForSignals(() => stop.Request()).Run(ct => ReadAsync(stop, ct));

    protected override void Stop() => loop.Stop();

    async Task ReadAsync(AppStop stop, CancellationToken ct) {
        while (await input.ReadLineAsync(ct).ConfigureAwait(false) is { } line) {
            if (string.IsNullOrWhiteSpace(line)) {
                continue;
            }
            var answer = await PipeProtocol.AnswerAsync(line, Channel, ct).ConfigureAwait(false);
            await output.WriteLineAsync(answer).ConfigureAwait(false);
            await output.FlushAsync(ct).ConfigureAwait(false);
        }
        stop.Request(0);
    }
}
