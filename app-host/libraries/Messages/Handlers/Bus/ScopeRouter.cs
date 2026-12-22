namespace Messages.Handlers;

using Microsoft.Extensions.Logging;

sealed class ScopeRouter(ILogger logger) {
    readonly object gate = new();
    Bus[] joined = [];

    internal IDisposable Join(Bus bus) {
        lock (gate) {
            if (!joined.Contains(bus)) {
                joined = [.. joined, bus];
            }
        }
        return new Unsubscribe(() => Leave(bus));
    }

    internal void Leave(Bus bus) {
        lock (gate) {
            joined = [.. joined.Where(b => b != bus)];
        }
    }

    internal void Route(ScopeRun run, Bus origin) {
        Bus[] targets;
        lock (gate) {
            targets = joined;
        }
        foreach (var target in targets.Where(t => t != origin)) {
            _ = RunInAsync(run, target);
        }
    }

    async Task RunInAsync(ScopeRun run, Bus target) {
        var message = run.Message.GetType().Name;
        try {
            var envelope = await run.RunInAsync(target).ConfigureAwait(false);
            if (envelope.Exception is { } thrown) {
                logger.LogWarning(thrown, "The run of {Message} in another scope threw.", message);
            } else if (envelope.Error is { } error) {
                logger.LogWarning(
                    "The run of {Message} in another scope gave {Code}: {Text}", message, error.Code, error.Message);
            }
        } catch (ObjectDisposedException e) {
            logger.LogDebug(e, "The scope of the run of {Message} ended.", message);
        } catch (Exception e) {
            logger.LogWarning(e, "The run of {Message} in another scope threw.", message);
        }
    }
}
