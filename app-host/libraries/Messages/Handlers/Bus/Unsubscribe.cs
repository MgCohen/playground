namespace Messages.Handlers;

sealed class Unsubscribe(Action remove) : IDisposable {
    Action? remove = remove;

    public void Dispose() => Interlocked.Exchange(ref remove, null)?.Invoke();
}
