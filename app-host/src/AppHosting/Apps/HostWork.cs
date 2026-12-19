namespace AppHosting;

// Marks the flow of a send. Stop in a send only requests the stop: a wait there is a deadlock,
// because the stop waits for the sends.
static class HostWork {
    static readonly AsyncLocal<bool> current = new();

    public static bool IsCurrent => current.Value;

    public static void Mark() => current.Value = true;

    public static Task Run(Func<Task> work) => Task.Run(() => {
        Mark();
        return work();
    });
}
