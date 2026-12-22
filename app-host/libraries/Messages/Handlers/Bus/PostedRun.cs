namespace Messages.Handlers;

sealed class PostedRun(Action cancel) {
    int claimed;

    internal bool Claim() => Interlocked.Exchange(ref claimed, 1) == 0;

    internal void Cancel() {
        if (Claim()) {
            cancel();
        }
    }
}
