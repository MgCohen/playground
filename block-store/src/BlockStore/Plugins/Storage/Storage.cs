using System.Collections.Concurrent;

namespace BlockStore.Plugins.Storage;

/// <summary>An entity that a repository can keep. The version increases at each save.</summary>
public interface IEntity
{
    string Id { get; }

    long Version { get; }
}

/// <summary>
/// Extension point: the storage backend. A slice asks for <c>IRepository&lt;T&gt;</c> of its type.
/// The infrastructure decides memory, SQLite, files or Notion.
/// </summary>
public interface IRepository<T>
    where T : class, IEntity
{
    Task<T?> GetAsync(string id, CancellationToken ct = default);

    Task<IReadOnlyList<T>> ListAsync(Func<T, bool>? where = null, CancellationToken ct = default);

    /// <summary>Saves the entity with version + 1. If <paramref name="expectedVersion"/> is set and differs, the save fails.</summary>
    Task<SaveResult<T>> SaveAsync(T entity, long? expectedVersion, Func<T, long, T> withVersion, CancellationToken ct = default);

    Task DeleteAsync(string id, CancellationToken ct = default);
}

public sealed record SaveResult<T>(T? Saved, long? ActualVersion)
{
    public bool Conflict => Saved is null;
}

/// <summary>The default backend of the spike. One dictionary for each entity type.</summary>
public sealed class InMemoryRepository<T> : IRepository<T>
    where T : class, IEntity
{
    private readonly ConcurrentDictionary<string, T> items = new();
    private readonly Lock gate = new();

    public Task<T?> GetAsync(string id, CancellationToken ct = default) =>
        Task.FromResult(items.TryGetValue(id, out var item) ? item : null);

    public Task<IReadOnlyList<T>> ListAsync(Func<T, bool>? where = null, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<T>>(items.Values.Where(where ?? (_ => true)).ToList());

    public Task<SaveResult<T>> SaveAsync(T entity, long? expectedVersion, Func<T, long, T> withVersion, CancellationToken ct = default)
    {
        lock (gate)
        {
            var current = items.TryGetValue(entity.Id, out var existing) ? existing.Version : 0;
            if (expectedVersion is { } expected && expected != current)
            {
                return Task.FromResult(new SaveResult<T>(null, current));
            }

            var saved = withVersion(entity, current + 1);
            items[entity.Id] = saved;
            return Task.FromResult(new SaveResult<T>(saved, saved.Version));
        }
    }

    public Task DeleteAsync(string id, CancellationToken ct = default)
    {
        items.TryRemove(id, out _);
        return Task.CompletedTask;
    }
}

public static class Ids
{
    public static string New(string prefix) => $"{prefix}_{Guid.NewGuid():N}"[..(prefix.Length + 13)];
}
