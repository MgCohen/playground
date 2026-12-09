using System.IO.Compression;
using Orchestrator.Cli;
using Orchestrator.Core.Contract;
using Orchestrator.Core.Events;
using Orchestrator.Store;
using Orchestrator.Store.Local;

namespace Orchestrator.Tests;

/// <summary>
/// FX2: the store archive, the store alarm, the supervisor live check and the parallel read of the envelopes.
/// Each test uses its own temp store, never the real store.
/// </summary>
[NonParallelizable]
public sealed class StoreArchiveTests
{
    static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;

    static string NewStore() => Directory.CreateTempSubdirectory("orch-archive-").FullName;

    static void Put(string root, string path, string text)
    {
        var full = Path.Combine(root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, text);
    }

    static string Day(DateTimeOffset time) => time.UtcDateTime.ToString("yyyy-MM-dd");

    static string Ms(DateTimeOffset time) => time.ToUnixTimeMilliseconds().ToString();

    /// <summary>Old and new envelopes and bodies, old and new mirror files, and one archived session.</summary>
    static string Seed(DateTimeOffset old)
    {
        var root = NewStore();
        foreach (var (time, n) in new[] { (old, "a"), (old, "b"), (Now, "c") })
        {
            Put(root, $"events/{Day(time)}/{Ms(time)}-{n}.json", $"{{\"id\":\"{Ms(time)}-{n}\"}}");
            Put(root, $"bodies/{Day(time)}/{Ms(time)}-{n}.json", $"{{\"text\":\"{n}\"}}");
        }
        Put(root, $"sessions/live1/mirror/{Ms(old)}-m1.json", "old mirror");
        Put(root, $"sessions/live1/mirror/{Ms(Now)}-m2.json", "new mirror");
        Put(root, "sessions/live1/session.json", "{}");
        Put(root, "sessions/gone1/session.json", "{\"archived\":true}");
        Put(root, $"sessions/gone1/mirror/{Ms(Now)}-m3.json", "mirror of an archived session");
        return root;
    }

    static HashSet<string> ZipNames(string zip)
    {
        using var read = ZipFile.OpenRead(zip);
        return read.Entries.Select(e => e.FullName).ToHashSet();
    }

    [Test]
    public void The_archive_moves_old_days_old_mirror_files_and_archived_sessions_and_keeps_the_rest()
    {
        var old = Now.AddDays(-20);
        var root = Seed(old);
        try
        {
            var keep = new HashSet<string> { $"events/{Day(old)}/{Ms(old)}-b.json" };
            var kept = new List<string>();
            var items = StoreArchive.Plan(root, Now.AddDays(-7), new Dictionary<string, DateTimeOffset> { ["gone1"] = old }, keep, kept);
            var result = StoreArchive.Run(root, items, kept, dryRun: false);

            var zip = Path.Combine(StoreArchive.FolderOf(root), $"{StoreArchive.Month(old)}.zip");
            Assert.That(ZipNames(zip), Is.EquivalentTo(new[]
            {
                $"events/{Day(old)}/{Ms(old)}-a.json", $"bodies/{Day(old)}/{Ms(old)}-a.json", $"bodies/{Day(old)}/{Ms(old)}-b.json",
                $"sessions/live1/mirror/{Ms(old)}-m1.json", "sessions/gone1/session.json", $"sessions/gone1/mirror/{Ms(Now)}-m3.json",
            }));
            Assert.That(result.Total, Is.EqualTo(6));
            Assert.That(kept, Is.EquivalentTo(keep));
            Assert.That(File.Exists(Path.Combine(root, $"events/{Day(old)}/{Ms(old)}-b.json")), Is.True, "the kept envelope stays");
            Assert.That(File.Exists(Path.Combine(root, $"events/{Day(Now)}/{Ms(Now)}-c.json")), Is.True, "a new envelope stays");
            Assert.That(File.Exists(Path.Combine(root, $"sessions/live1/mirror/{Ms(Now)}-m2.json")), Is.True, "a new mirror file stays");
            Assert.That(Directory.Exists(Path.Combine(root, "sessions/gone1")), Is.False, "the empty folder of the archived session goes");
            Assert.That(Directory.Exists(Path.Combine(root, $"bodies/{Day(old)}")), Is.False, "the empty day folder goes");
            Assert.That(StoreArchive.Find(root, $"events/{Day(old)}/{Ms(old)}-a.json")?.Text, Is.EqualTo($"{{\"id\":\"{Ms(old)}-a\"}}"));
            Assert.That(StoreArchive.ZipOfSession(root, "gone"), Is.EqualTo(zip));
        }
        finally
        {
            Directory.Delete(root, true);
            Directory.Delete(StoreArchive.FolderOf(root), true);
        }
    }

    [Test]
    public void A_dry_run_moves_nothing()
    {
        var old = Now.AddDays(-20);
        var root = Seed(old);
        try
        {
            var kept = new List<string>();
            var items = StoreArchive.Plan(root, Now.AddDays(-7), new Dictionary<string, DateTimeOffset>(), new HashSet<string>(), kept);
            var result = StoreArchive.Run(root, items, kept, dryRun: true);
            Assert.That(result.Total, Is.EqualTo(5));
            Assert.That(Directory.Exists(StoreArchive.FolderOf(root)), Is.False);
            Assert.That(File.Exists(Path.Combine(root, $"events/{Day(old)}/{Ms(old)}-a.json")), Is.True);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Test]
    public void A_run_after_a_stop_finds_the_files_in_the_zip_and_deletes_them_only_then()
    {
        var old = Now.AddDays(-20);
        var root = Seed(old);
        try
        {
            var cut = Now.AddDays(-7);
            var kept = new List<string>();
            StoreArchive.Run(root, StoreArchive.Plan(root, cut, new Dictionary<string, DateTimeOffset>(), new HashSet<string>(), kept), kept, dryRun: false);
            // A stop after the replace of the zip: the source file is back, with the same bytes as in the zip.
            Put(root, $"events/{Day(old)}/{Ms(old)}-a.json", $"{{\"id\":\"{Ms(old)}-a\"}}");
            // A stop before the replace: a partial new zip stays.
            File.WriteAllText(Path.Combine(StoreArchive.FolderOf(root), $"{StoreArchive.Month(old)}.zip.new"), "partial");

            kept.Clear();
            var again = StoreArchive.Run(root, StoreArchive.Plan(root, cut, new Dictionary<string, DateTimeOffset>(), new HashSet<string>(), kept), kept, dryRun: false);

            Assert.That(again.Total, Is.EqualTo(1));
            Assert.That(File.Exists(Path.Combine(root, $"events/{Day(old)}/{Ms(old)}-a.json")), Is.False);
            Assert.That(ZipNames(Path.Combine(StoreArchive.FolderOf(root), $"{StoreArchive.Month(old)}.zip")), Has.Count.EqualTo(5));
            Assert.That(File.Exists(Path.Combine(StoreArchive.FolderOf(root), $"{StoreArchive.Month(old)}.zip.new")), Is.False);

            // A file with the same name and other bytes stays in the store.
            Put(root, $"events/{Day(old)}/{Ms(old)}-a.json", "other bytes");
            kept.Clear();
            var conflict = StoreArchive.Run(root, StoreArchive.Plan(root, cut, new Dictionary<string, DateTimeOffset>(), new HashSet<string>(), kept), kept, dryRun: false);
            Assert.That(conflict.Total, Is.EqualTo(0));
            Assert.That(File.Exists(Path.Combine(root, $"events/{Day(old)}/{Ms(old)}-a.json")), Is.True);
            Assert.That(kept.Single(), Does.Contain("another file"));
        }
        finally
        {
            Directory.Delete(root, true);
            Directory.Delete(StoreArchive.FolderOf(root), true);
        }
    }

    [Test]
    public void Orch_store_archive_moves_old_envelopes_and_orch_read_finds_them_in_the_zip()
    {
        var root = NewStore();
        Environment.SetEnvironmentVariable("ORCH_STORE", root);
        try
        {
            var clock = new ManualClock(Now.AddDays(-10));
            var writer = new EventStream(root, clock, writer: "w");
            writer.Open();
            var old = writer.Append(EventKinds.SessionTool, Parties.Session("s1"), Parties.Supervisor, new Dictionary<string, object?> { ["text"] = "old" }, session: "s1");
            clock.Advance(TimeSpan.FromDays(10));
            var fresh = writer.Append(EventKinds.SessionTool, Parties.Session("s1"), Parties.Supervisor, new Dictionary<string, object?> { ["text"] = "new" }, session: "s1");
            new FileStore(root).Log("supervisor started");

            var output = new StringWriter();
            Assert.That(Cli.Cli.Run(["store", "archive"], output, output, root), Is.EqualTo(0), output.ToString());
            Assert.That(output.ToString(), Does.Contain("Moved 2 files"));

            var read = new StringWriter();
            Assert.That(Cli.Cli.Run(["read", old.Id], read, read, root), Is.EqualTo(0), read.ToString());
            Assert.That(read.ToString(), Does.Contain("is archived in").And.Contain(old.Id));
            Assert.That(new FileStore(root).Events.Find(fresh.Id), Is.Not.Null);

            var missing = new StringWriter();
            Assert.That(Cli.Cli.Run(["read", "1700000000000-nothere-w"], missing, missing, root), Is.EqualTo(1));
            Assert.That(missing.ToString(), Does.Contain("do not have it"));

            var size = new StringWriter();
            Assert.That(Cli.Cli.Run(["store", "size"], size, size, root), Is.EqualTo(0), size.ToString());
        }
        finally
        {
            Environment.SetEnvironmentVariable("ORCH_STORE", null);
            Directory.Delete(root, true);
            if (Directory.Exists(StoreArchive.FolderOf(root))) Directory.Delete(StoreArchive.FolderOf(root), true);
        }
    }

    [Test]
    public void The_store_alarm_warns_above_250000_files_or_15000_events_in_one_day()
    {
        Assert.That(new StoreSize(250_000, "2026-12-08", 15_000).Warnings(), Is.Empty);
        Assert.That(new StoreSize(250_001, "2026-12-08", 10).Warnings().Single(), Does.Contain("250,001 files").Or.Contain("250.001 files").Or.Contain("files, more than"));
        Assert.That(new StoreSize(10, "2026-12-08", 15_001).Warnings().Single(), Does.Contain("2026-12-08"));

        var root = NewStore();
        try
        {
            Put(root, "events/2026-12-08/1-a.json", "{}");
            Put(root, "events/2026-12-08/2-b.json", "{}");
            Put(root, "events/2026-12-09/3-c.json", "{}");
            Put(root, "version.json", "{}");
            var size = StoreHealth.Measure(root);
            Assert.That((size.Files, size.BusiestDay, size.BusiestDayEvents), Is.EqualTo((4, "2026-12-08", 2)));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Test]
    public void The_live_check_needs_the_sessions_of_this_store_on_the_port_and_a_fresh_heartbeat()
    {
        var root = NewStore();
        string[] mine = ["s1", "s2"];
        try
        {
            Assert.That(ToolCommands.LiveCheck(root, 7, Now, null, mine).Live, Is.False, "no answer");
            var silent = ToolCommands.LiveCheck(root, 7, Now, mine, mine);
            Assert.That(silent.Live, Is.False, "a supervisor that writes nothing here");
            Assert.That(silent.Lines[^1], Does.Contain("writes no heartbeat"));

            StoreHealth.Beat(root, Now.AddSeconds(-3));
            var split = ToolCommands.LiveCheck(root, 7, Now, [], mine);
            Assert.That(split.Live, Is.False, "the supervisor of the incident: it answers with [] while this store has sessions");
            Assert.That(split.Lines[^1], Does.Contain("another store root"));
            Assert.That(ToolCommands.LiveCheck(root, 7, Now, ["x9"], mine).Live, Is.False, "other sessions: another store");
            Assert.That(ToolCommands.LiveCheck(root, 7, Now, [], []).Live, Is.True, "an empty store and an empty list are the same store");

            File.Delete(Path.Combine(root, StoreHealth.SupervisorHeartbeat));
            new FileStore(root).Log("tick");
            Assert.That(ToolCommands.LiveCheck(root, 7, DateTimeOffset.UtcNow, mine, mine).Live, Is.True, "an old supervisor with a fresh log line");

            StoreHealth.Beat(root, Now.AddMinutes(-5));
            Assert.That(ToolCommands.LiveCheck(root, 7, Now, mine, mine).Live, Is.False, "a heartbeat older than 60 s");
            StoreHealth.Beat(root, Now.AddSeconds(-3));
            var live = ToolCommands.LiveCheck(root, 7, Now, ["s2", "s3"], mine);
            Assert.That(live.Live, Is.True);
            Assert.That(StoreHealth.LastBeat(root)?.Pid, Is.EqualTo(Environment.ProcessId));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Test]
    public void The_parallel_read_keeps_the_name_order_of_the_envelopes()
    {
        var root = NewStore();
        try
        {
            var clock = new ManualClock(Now.AddDays(-1));
            var writer = new EventStream(root, clock, writer: "w");
            writer.Open();
            for (var i = 0; i < 400; i++)
            {
                writer.Append(EventKinds.SessionTool, Parties.Session("s1"), Parties.Supervisor, new Dictionary<string, object?> { ["text"] = $"t{i}" }, session: "s1");
                clock.Advance(TimeSpan.FromSeconds(7));
            }
            var ids = new LocalEventRepository(root).ReadFrom(0).Select(d => d.Id).ToList();
            var names = Directory.EnumerateFiles(Path.Combine(root, StoreFiles.Events), "*.json", SearchOption.AllDirectories)
                .Select(p => Path.GetFileNameWithoutExtension(p)!).Order(Core.Ordering.Names.Order).ToList();
            Assert.That(ids, Is.EqualTo(names));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }
}
