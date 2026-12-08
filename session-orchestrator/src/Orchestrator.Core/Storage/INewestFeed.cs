namespace Orchestrator.Core.Storage;

/// <summary>
/// An optional port of an append-only repository with time ids, such as the envelopes: the entities from the newest
/// back, read only when the caller asks for the next one. A query with a limit stops after a few reads and does not
/// read the full history. A repository without this port gives the same entities through its full list.
/// </summary>
public interface INewestFeed<T>
{
    /// <summary>
    /// The entities, newest first. With <paramref name="sinceMs"/>: only the entities with an id time at or after it,
    /// and the read stops at the first older entity.
    /// </summary>
    IEnumerable<T> Newest(long? sinceMs);
}
