using Orchestrator.Core.Contract;
using Orchestrator.Core.Events;

namespace Orchestrator.Tests;

/// <summary>
/// FX2 follow-up: a refused tool call (auto mode) and a failed delivery are <c>blocked</c> envelopes of the plugin,
/// but not a stop latch. The supervisor reported a working session as not responding (fault stop-latch).
/// </summary>
[NonParallelizable]
public sealed class StopLatchTests
{
    static void Blocked(Rig rig, string id, string? reason) =>
        rig.Store.Events.Append(EventKinds.Blocked, Parties.Session(id), Parties.User,
            new Dictionary<string, object?> { ["text"] = reason ?? "delivery unblocked", ["reason"] = reason }, session: id);

    [Test]
    public void A_refused_tool_call_or_a_failed_delivery_is_not_a_stop_latch()
    {
        using var rig = new Rig();
        var id = rig.Create("start", "s");
        Blocked(rig, id, "tool-refused");
        Assert.That(rig.Store.StopLatch(id), Is.Null);
        Blocked(rig, id, "delivery failed");
        Assert.That(rig.Store.StopLatch(id), Is.Null);
    }

    [Test]
    public void A_refused_delivery_is_a_stop_latch_until_the_delivery_works_again()
    {
        using var rig = new Rig();
        var id = rig.Create("start", "s");
        Blocked(rig, id, "stop hook latch");
        Blocked(rig, id, "tool-refused");
        Assert.That(rig.Store.StopLatch(id)?.Reason, Is.EqualTo("stop hook latch"), "a later refused tool call does not hide the latch");
        Blocked(rig, id, null);
        Assert.That(rig.Store.StopLatch(id)?.Reason, Is.Null);
    }
}
