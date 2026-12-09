using Orchestrator.Core.Contract;
using Orchestrator.Core.Events;
using Orchestrator.Core.Leases;
using Orchestrator.Core.Lifecycle;
using Orchestrator.Providers.ClaudeCode;
using Orchestrator.Store;
using Orchestrator.Store.Local;

namespace Orchestrator.Tests;

/// <summary>
/// FX4: the supervisor sends no parent notice whose action is already done, whose condition is false, or that repeats
/// with no change. Each test is one case of the root vsa-review on 2026-12-09. The real alarms stay.
/// </summary>
[NonParallelizable]
public sealed class NoticeNoiseTests
{
    static int Notices(Rig t, string to, string kind) =>
        t.Store.Events.All().Count(e => e.Kind == EventKinds.Notice && e.To == Parties.Session(to) && t.Store.Events.Fields(e).GetValueOrDefault("kind") as string == kind);

    static async Task Cycles(Rig t, int count)
    {
        for (var i = 0; i < count; i++) await t.Cycle();
    }

    /// <summary>A child in the app with an app record in a temporary app folder.</summary>
    sealed class AppChild : IDisposable
    {
        readonly string? old = AppRecords.Root;
        readonly string record;

        public AppChild(Rig t, string child)
        {
            var root = Directory.CreateTempSubdirectory("orch-app-").FullName;
            AppRecords.Root = root;
            var appId = $"local_{child}";
            t.Store.Change(child, e => e with { Engine = e.Engine with { AppId = appId, Imported = true } });
            var folder = Path.Combine(root, "claude_x", "claude-code-sessions", "account", "org");
            Directory.CreateDirectory(folder);
            record = Path.Combine(folder, $"{appId}.json");
            Archived(false);
        }

        public void Archived(bool archived) => File.WriteAllText(record, $"{{ \"isArchived\": {(archived ? "true" : "false")} }}");

        public void Dispose() => AppRecords.Root = old;
    }

    [Test]
    public async Task Case_1_an_orch_archive_that_does_the_app_side_first_gives_no_archived_in_app_notice()
    {
        using var t = new Rig();
        var parent = await t.Started();
        var child = t.Create("work", "child", parent);
        await Cycles(t, 3);
        using var app = new AppChild(t, child);
        var lifecycle = new Lifecycle(t.Store);
        lifecycle.StartArchive([child], Parties.Session(parent));
        app.Archived(true);
        await t.Cycle();
        t.Clock.Advance(TimeSpan.FromMinutes(3));
        await t.Cycle();
        Assert.That(Notices(t, parent, "child-archived-in-app"), Is.Zero, "orch archive runs: the store side follows");
        lifecycle.Archive(child, Parties.Session(parent), force: false);
        await Cycles(t, 2);
        Assert.That(new StateReader(t.Store).State(child).File?.State, Is.EqualTo(States.Archived));
        Assert.That(Notices(t, parent, "child-archived-in-app"), Is.Zero);
    }

    [Test]
    public async Task Case_1_an_archive_in_the_app_only_gives_one_notice_at_the_deadline_with_no_claim_about_who_did_it()
    {
        using var t = new Rig();
        var parent = await t.Started();
        var child = t.Create("work", "child", parent);
        await Cycles(t, 3);
        using var app = new AppChild(t, child);
        app.Archived(true);
        await t.Cycle();
        Assert.That(Notices(t, parent, "child-archived-in-app"), Is.Zero, "no notice before the deadline: an orch archive can still follow");
        t.Clock.Advance(TimeSpan.FromMinutes(3));
        await Cycles(t, 2);
        Assert.That(Notices(t, parent, "child-archived-in-app"), Is.EqualTo(1), "a real alarm: the store side is not archived");
        var notice = t.Store.Events.All().Last(e => e.Kind == EventKinds.Notice && t.Store.Events.Fields(e).GetValueOrDefault("kind") as string == "child-archived-in-app");
        Assert.That(t.Store.Renderer.Text(notice), Does.Not.Contain("The user archived"));
    }

    [Test]
    public async Task Case_2_a_child_that_its_parent_archived_gives_no_archived_notice_and_one_that_the_user_archived_does()
    {
        using var t = new Rig();
        var parent = await t.Started();
        var byParent = t.Create("work", "by parent", parent);
        var byUser = t.Create("work", "by user", parent);
        await Cycles(t, 3);
        new Lifecycle(t.Store).Archive(byParent, Parties.Session(parent), force: false);
        new Lifecycle(t.Store).Archive(byUser, Parties.User, force: false);
        await Cycles(t, 2);
        Assert.That(Notices(t, parent, "child-archived"), Is.EqualTo(1));
        var notice = t.Store.Events.All().Single(e => e.Kind == EventKinds.Notice && t.Store.Events.Fields(e).GetValueOrDefault("kind") as string == "child-archived");
        Assert.That(t.Store.Renderer.Text(notice), Does.Contain("by user"), "the user archived it: the parent must know");
    }

    static void Latch(Rig t, string id, string? reason) =>
        t.Store.Events.Append(EventKinds.Blocked, Parties.Session(id), Parties.User,
            new Dictionary<string, object?> { ["text"] = reason ?? "delivery unblocked", ["reason"] = reason }, session: id);

    [Test]
    public async Task Case_3_a_child_with_no_open_question_that_responds_again_gives_no_responding_notice()
    {
        using var t = new Rig();
        var parent = await t.Started();
        var child = t.Create("work", "child", parent);
        await Cycles(t, 3);
        Latch(t, child, "stop hook latch");
        await t.Cycle();
        Assert.That(Notices(t, parent, "child-not-responding"), Is.EqualTo(1), "a real stop latch stays an alarm");
        Latch(t, child, null);
        await Cycles(t, 2);
        Assert.That(new StateReader(t.Store).State(child).File?.State, Is.Not.EqualTo(States.NotResponding));
        Assert.That(Notices(t, parent, "child-responding"), Is.Zero, "no open question: the child is not under \"Waits for you\"");

        t.Decide(child, "d1", "high", null);
        Latch(t, child, "stop hook latch");
        await t.Cycle();
        Latch(t, child, null);
        await Cycles(t, 2);
        Assert.That(Notices(t, parent, "child-responding"), Is.EqualTo(1), "an open question: the parent shows it under \"Waits for you\"");
    }

    static async Task<(Rig Rig, string Parent, string Child)> DoneChild(Rig t)
    {
        var parent = await t.Started();
        var child = t.Create("work", "child", parent);
        t.Runner.OnRun = r => { if (r.Id == child) t.Store.SaveReport(child, ReportStates.Done, "done"); };
        await Cycles(t, 3);
        t.Runner.OnRun = null;
        Assert.That(new StateReader(t.Store).State(child).File?.State, Is.EqualTo(States.Done));
        return (t, parent, child);
    }

    [Test]
    public async Task Case_4_a_done_child_that_comes_back_to_done_with_no_new_report_gets_no_second_reminder()
    {
        using var t = new Rig();
        var (_, parent, child) = await DoneChild(t);
        t.Clock.Advance(TimeSpan.FromMinutes(61));
        await Cycles(t, 2);
        Assert.That(Notices(t, parent, "archive-reminder"), Is.EqualTo(1));

        var states = new StateReader(t.Store);
        for (var i = 0; i < 3; i++)
        {
            states.Save(child, states.State(child).File! with { State = States.Running });
            t.Clock.Advance(TimeSpan.FromMinutes(10));
            await Cycles(t, 2);
            Assert.That(states.State(child).File?.State, Is.EqualTo(States.Done));
        }
        Assert.That(Notices(t, parent, "archive-reminder"), Is.EqualTo(1), "running to done with the same report: no change, no new reminder");

        t.Store.SaveReport(child, ReportStates.Done, "done again");
        t.Clock.Advance(TimeSpan.FromMinutes(61));
        await Cycles(t, 2);
        Assert.That(Notices(t, parent, "archive-reminder"), Is.EqualTo(2), "a new report is a change: one new reminder");
    }

    [Test]
    public async Task Case_4_an_open_pr_on_the_git_host_stops_the_reminder_until_it_closes()
    {
        using var t = new Rig();
        var (_, parent, _) = await DoneChild(t);
        t.PullRequests.Open = 1;
        t.Clock.Advance(TimeSpan.FromMinutes(61));
        await Cycles(t, 3);
        Assert.That(Notices(t, parent, "archive-reminder"), Is.Zero, "a PR that the child opened with gh is open work");
        Assert.That(t.PullRequests.Calls, Is.EqualTo(1), "one gh check, then a wait");

        t.PullRequests.Open = 0;
        t.Clock.Advance(TimeSpan.FromMinutes(61));
        await Cycles(t, 2);
        Assert.That(Notices(t, parent, "archive-reminder"), Is.EqualTo(1));
    }

    [Test]
    public void Case_5_a_new_turn_after_a_long_idle_time_is_not_hung_and_a_quiet_turn_is()
    {
        using var t = new Rig();
        var id = t.Create("work");
        t.Store.Events.Append(EventKinds.TurnStart, Parties.Supervisor, Parties.Session(id), new Dictionary<string, object?> { ["text"] = "start" }, null, id);
        t.Clock.Advance(TimeSpan.FromHours(8));
        t.MakeLive(id, leaseAge: TimeSpan.FromHours(1), heartbeatAge: TimeSpan.Zero);
        t.Store.WriteJson(id, new Status("running", null, Times.Format(t.Clock.Now - TimeSpan.FromSeconds(10))), StoreFiles.Status);
        var reader = new StateReader(t.Store);
        var snapshot = reader.Read(id, t.Clock.Now, supervisorTurn: false, failedTurns: false);
        Assert.That(snapshot.SinceEvent, Is.LessThan(TimeSpan.FromMinutes(1)), "the quiet time before the turn does not count");
        Assert.That(Machine.Fault(snapshot), Is.Null);

        t.Clock.Advance(TimeSpan.FromMinutes(31));
        Files.Write(t.Store.PathOf(id, StoreFiles.Heartbeat), Times.Format(t.Clock.Now));
        snapshot = reader.Read(id, t.Clock.Now, supervisorTurn: false, failedTurns: false);
        Assert.That(Machine.Fault(snapshot), Is.EqualTo(Faults.HungTurn), "a turn with no event for 31 min is still hung");
    }
}
