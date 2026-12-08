using Orchestrator.Core.Contract;
using Orchestrator.Core.Events;
using Orchestrator.Store;
using Orchestrator.Cli;
using Orchestrator.Store.Local;

namespace Orchestrator.Tests;

/// <summary>
/// The newest-first read of the stream (finding ST1): a page of the newest envelopes opens only the files that it
/// needs, and the session filter uses the session index. The results are the same as the full read.
/// </summary>
[NonParallelizable]
public sealed class NewestReadTests
{
    static Dictionary<string, object?> Data(string text) => new() { ["text"] = text, ["state"] = "done", ["summary"] = text };

    /// <summary>A store with 300 envelopes of 3 sessions over 4 days, the newest day today.</summary>
    static (string Folder, string[] Sessions) Seed()
    {
        var folder = Directory.CreateTempSubdirectory("orch-newest-").FullName;
        var sessions = new[] { "aaaa1111-0000-0000-0000-000000000001", "bbbb2222-0000-0000-0000-000000000002", "cccc3333-0000-0000-0000-000000000003" };
        var clock = new ManualClock(DateTimeOffset.UtcNow - TimeSpan.FromDays(3));
        var writer = new EventStream(folder, clock, writer: "w");
        writer.Open();
        for (var i = 0; i < 300; i++)
        {
            var s = sessions[i % 3 == 0 && i > 150 ? 0 : i % 2 + 1];
            writer.Append(EventKinds.SessionTool, Parties.Session(s), Parties.Supervisor, Data($"t{i}"), session: s);
            clock.Advance(TimeSpan.FromMinutes(14));
        }
        return (folder, sessions);
    }

    static List<string> Ids(IEnumerable<Event> events) => events.Select(e => e.Id).ToList();

    /// <summary>The expected result: all envelopes, the filter, newest first, then the limit.</summary>
    static List<string> Expected(string folder, StreamQuery query) =>
        Ids(new FileStore(folder).Events.All().Where(e => query.Matches(e) && (query.Since is null || StreamQuery.IdTime(e.Id) >= query.Since.Value.ToUnixTimeMilliseconds()))
            .Reverse().Take(query.Limit ?? int.MaxValue));

    [Test]
    public void A_newest_page_gives_the_same_envelopes_as_the_full_read()
    {
        var (folder, sessions) = Seed();
        try
        {
            foreach (var query in new[]
            {
                new StreamQuery { Newest = true, Limit = 2 },
                new StreamQuery { Newest = true, Limit = 5, Session = sessions[0] },
                new StreamQuery { Newest = true, Limit = 5, Session = sessions[1][..8] },
                new StreamQuery { Newest = true, Limit = 400, Session = sessions[2] },
                new StreamQuery { Newest = true, Limit = 7, Session = sessions[1], Since = DateTimeOffset.UtcNow - TimeSpan.FromDays(1) },
                new StreamQuery { Newest = true, Limit = 3, Session = "ffff" },
            })
                Assert.That(Ids(new FileStore(folder).Query(query)), Is.EqualTo(Expected(folder, query)), $"{query}");
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    [Test]
    public void A_newest_page_opens_only_the_files_that_it_needs()
    {
        var (folder, sessions) = Seed();
        try
        {
            var repo = new LocalEventRepository(folder);
            var newest = repo.Newest(null).Take(2).ToList();
            Assert.That(newest, Has.Count.EqualTo(2));
            Assert.That(repo.Opens, Is.EqualTo(2));
            Assert.That(repo.Listings, Is.Zero, "no day folder is read in full");

            // Session 0 has an envelope at each third envelope after the middle: a page of 2 opens about 6 files.
            var store = new FileStore(folder);
            var page = store.Query(new StreamQuery { Newest = true, Limit = 2, Session = sessions[0] });
            Assert.That(page, Has.Count.EqualTo(2));
            Assert.That(((LocalEventRepository)store.Repositories.Events).Opens, Is.LessThan(10));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    [Test]
    public void A_since_time_stops_the_read_at_the_first_older_file()
    {
        var (folder, _) = Seed();
        try
        {
            var repo = new LocalEventRepository(folder);
            var since = DateTimeOffset.UtcNow - TimeSpan.FromHours(10);
            var recent = repo.Newest(since.ToUnixTimeMilliseconds()).ToList();
            Assert.That(recent, Is.Not.Empty);
            Assert.That(recent.All(d => StreamQuery.IdTime(d.Id) >= since.ToUnixTimeMilliseconds()));
            Assert.That(repo.Opens, Is.EqualTo(recent.Count), "no file older than the since time is opened");
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    [Test]
    public void A_stream_that_read_the_store_gives_the_newest_page_from_memory()
    {
        var (folder, sessions) = Seed();
        try
        {
            var store = new FileStore(folder);
            var all = store.Events.All();
            var repo = (LocalEventRepository)store.Repositories.Events;
            var page = store.Query(new StreamQuery { Newest = true, Limit = 3, Session = sessions[1] });
            Assert.That(repo.Opens, Is.Zero);
            Assert.That(Ids(page), Is.EqualTo(Ids(all.Where(e => e.Session == sessions[1]).Reverse().Take(3))));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    [Test]
    public void The_session_filter_uses_the_index_and_matches_a_prefix()
    {
        var (folder, sessions) = Seed();
        try
        {
            var store = new FileStore(folder);
            foreach (var session in new[] { sessions[0], sessions[1][..4], "AAAA1111", "ffff" })
            {
                var query = new StreamQuery { Session = session };
                Assert.That(Ids(store.Query(query)), Is.EqualTo(Ids(store.Events.All().Where(query.Matches))), session);
            }
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    [Test]
    public void Orch_events_newest_with_a_limit_reads_two_days_and_all_reads_the_full_history()
    {
        var (folder, sessions) = Seed();
        Environment.SetEnvironmentVariable("ORCH_STORE", folder);
        try
        {
            var full = Expected(folder, new StreamQuery { Newest = true, Limit = 1000, Session = sessions[2] });
            var windowStart = (DateTimeOffset.UtcNow - EventCommands.NewestWindow - TimeSpan.FromMinutes(1)).ToUnixTimeMilliseconds();
            var recent = full.Where(id => StreamQuery.IdTime(id) >= windowStart).ToList();
            Assert.That(recent.Count, Is.LessThan(full.Count), "the seed has envelopes older than the window");

            var output = new StringWriter();
            Assert.That(Cli.Cli.Run(["events", "--session", sessions[2], "--newest", "--limit", "1000", "--json"], output, output, folder), Is.EqualTo(0));
            var lines = output.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries);
            Assert.That(lines.Length, Is.InRange(recent.Count - 1, recent.Count));

            output = new StringWriter();
            Assert.That(Cli.Cli.Run(["events", "--session", sessions[2], "--newest", "--limit", "1000", "--all", "--json"], output, output, folder), Is.EqualTo(0));
            Assert.That(output.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries), Has.Length.EqualTo(full.Count));
        }
        finally
        {
            Environment.SetEnvironmentVariable("ORCH_STORE", null);
            Directory.Delete(folder, true);
        }
    }
}

