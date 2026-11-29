using System.Collections.Concurrent;

namespace BlockStore.Features.Documents.Domain;

public sealed record Change(string DocumentId, string Key, string Kind, long Version, DateTimeOffset At);

/// <summary>
/// Extension point: a listener for each write. Use it for a search index, a backlink index,
/// a webhook, a cache invalidation, or a mirror to Notion.
/// </summary>
public interface IChangeObserver
{
    ValueTask OnChangedAsync(Change change, CancellationToken ct);
}

/// <summary>Service: sends each change to all observers. The write slices call it after a save.</summary>
public sealed class ChangeFeed(IEnumerable<IChangeObserver> observers)
{
    public async ValueTask PublishAsync(Change change, CancellationToken ct)
    {
        foreach (var observer in observers)
        {
            await observer.OnChangedAsync(change, ct);
        }
    }
}

/// <summary>The built-in observer: keeps the last 100 changes in memory.</summary>
public sealed class ChangeLog : IChangeObserver
{
    private readonly ConcurrentQueue<Change> items = new();

    public IReadOnlyList<Change> Recent => items.Reverse().ToList();

    public ValueTask OnChangedAsync(Change change, CancellationToken ct)
    {
        items.Enqueue(change);
        while (items.Count > 100)
        {
            items.TryDequeue(out _);
        }

        return ValueTask.CompletedTask;
    }
}

/// <summary>Service: makes human keys (SPEC-1, TASK-12, DOC-3), one counter for each prefix.</summary>
public sealed class KeyAllocator
{
    private readonly ConcurrentDictionary<string, int> counters = new(StringComparer.OrdinalIgnoreCase);

    public string Next(string prefix) => $"{prefix.ToUpperInvariant()}-{counters.AddOrUpdate(prefix, 1, (_, n) => n + 1)}";
}
