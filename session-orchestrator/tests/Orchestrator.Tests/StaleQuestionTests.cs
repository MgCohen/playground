using Orchestrator.Core.Contract;
using Orchestrator.Core.Events;
using Orchestrator.Store;

namespace Orchestrator.Tests;

/// <summary>
/// FX2 follow-up: a supervisor that starts on a backlog (after a store move) forwarded old answered questions of an
/// archived child, and the plugin delivered each one to the root as a new turn. A question with an answer, or of an
/// archived session, is stale: no relay and no delivery.
/// </summary>
[NonParallelizable]
public sealed class StaleQuestionTests
{
    static Event Question(Rig rig, string thread) =>
        rig.Store.Events.All().Single(e => e.Kind == EventKinds.Question && e.Thread == thread && !e.IsForward);

    static IEnumerable<string?> Inbox(Rig rig, string session) => rig.Store.Undelivered(session).Select(e => e.Thread);

    [Test]
    public async Task An_answered_question_in_the_backlog_is_not_forwarded_and_not_delivered()
    {
        using var rig = new Rig();
        var root = rig.Create("root", "root");
        var child = rig.Create("child", "child", parent: root);
        rig.MakeLive(root, TimeSpan.Zero, TimeSpan.Zero);
        rig.MakeLive(child, TimeSpan.Zero, TimeSpan.Zero);
        rig.Decide(child, "d1", "high", null);
        rig.Decide(child, "d2", "high", null);
        new Messages(rig.Store).Answer(child, "d1", "yes");

        await rig.Cycle();

        Assert.That(rig.Store.Events.ForwardsOf(Question(rig, "d1").Id), Is.Empty, "the answer came before the relay");
        Assert.That(rig.Store.Events.ForwardsOf(Question(rig, "d2").Id).Select(f => f.To), Is.EqualTo(new[] { Parties.Session(root) }));
        Assert.That(Inbox(rig, root), Does.Contain("d2").And.Not.Contain("d1"));

        new Messages(rig.Store).Answer(child, "d2", "no");
        Assert.That(Inbox(rig, root), Does.Not.Contain("d2"), "a forward whose question got an answer is not delivered");
    }

    [Test]
    public async Task A_question_of_an_archived_session_is_not_forwarded_and_not_delivered()
    {
        using var rig = new Rig();
        var root = rig.Create("root", "root");
        var child = rig.Create("child", "child", parent: root);
        rig.MakeLive(root, TimeSpan.Zero, TimeSpan.Zero);
        rig.MakeLive(child, TimeSpan.Zero, TimeSpan.Zero);
        rig.Decide(child, "d3", "high", null);
        await rig.Cycle();
        Assert.That(Inbox(rig, root), Does.Contain("d3"));

        var late = rig.Create("late", "late", parent: root);
        rig.MakeLive(late, TimeSpan.Zero, TimeSpan.Zero);
        rig.Decide(late, "d4", "high", null);
        new Lifecycle(rig.Store).Archive(late, "user", force: true);
        new Lifecycle(rig.Store).Archive(child, "user", force: true);
        await rig.Cycle();

        Assert.That(rig.Store.Events.ForwardsOf(Question(rig, "d4").Id), Is.Empty);
        Assert.That(Inbox(rig, root), Does.Not.Contain("d3").And.Not.Contain("d4"));
        Assert.That(rig.Store.IsStale(Question(rig, "d3")), Is.True);
    }
}
