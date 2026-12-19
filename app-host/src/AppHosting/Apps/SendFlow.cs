namespace AppHosting;

// Tells if the current async flow is inside a send (a message on its way through the host routing).
// The stop waits for each send to end. So inside a send, Stop only requests the stop and returns:
// a wait there waits for itself.
static class SendFlow {
    static readonly AsyncLocal<bool> inside = new();

    public static bool IsInside => inside.Value;

    // Marks the current flow and the flows that start from it. The caller flow does not change.
    public static void Enter() => inside.Value = true;
}
