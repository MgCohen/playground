namespace AppHosting.Tests;

public class LifecycleTests {
    [Test]
    public async Task Stop_gives_the_exit_code_to_Completion() {
        var app = ProbeApp.On(new LocalHost()).Run();

        app.Stop(4);

        Assert.That(app.State, Is.EqualTo(AppState.Stopped));
        Assert.That(await app, Is.EqualTo(4));
    }

    [Test]
    public async Task AppStop_in_an_operation_stops_the_app_with_its_code() {
        var app = ProbeApp.On(new LocalHost())
            .WithOperations(set => set.Add("app/quit", (AppStop stop, int code) => stop.Request(code)))
            .Run();

        var result = await app.SendAsync(Operation.Of("app/quit", ("code", "3")));

        Assert.That(result.Error, Is.Null);
        Assert.That(await app.Completion.WaitAsync(TimeSpan.FromSeconds(5)), Is.EqualTo(3));
    }

    [Test]
    public async Task Stop_in_a_send_does_not_wait_for_itself() {
        ProbeApp? app = null;
        app = ProbeApp.On(new LocalHost())
            .WithOperations(set => set.Add("app/stop", () => app!.Stop(5)))
            .Run();

        var result = await app.SendAsync(Operation.Of("app/stop")).WaitAsync(TimeSpan.FromSeconds(5));

        Assert.That(result.Error, Is.Null);
        Assert.That(await app.Completion.WaitAsync(TimeSpan.FromSeconds(5)), Is.EqualTo(5));
    }

    [Test]
    public async Task The_stop_waits_for_the_sends_that_run() {
        var started = new TaskCompletionSource();
        var app = ProbeApp.On(new LocalHost())
            .WithOperations(set => set.Add("app/slow", async () => {
                started.SetResult();
                await Task.Delay(200);
                return "done";
            }))
            .Run();

        var send = app.SendAsync(Operation.Of("app/slow"));
        await started.Task;
        app.Stop();

        Assert.That(send.IsCompleted, Is.True);
        Assert.That((await send).Value, Is.EqualTo("done"));
    }

    [Test]
    public void A_host_is_for_one_app() {
        var host = new LocalHost();
        ProbeApp.On(host).Run().Stop();

        Assert.Throws<InvalidOperationException>(() => AppBuilder<ProbeApp>.WithHost(host));
    }

    [Test]
    public async Task A_stop_request_in_OnStart_runs_after_Run() {
        var app = AppBuilder<StopsAtStart>.WithHost(new LocalHost()).Run();

        Assert.That(await app.Completion.WaitAsync(TimeSpan.FromSeconds(5)), Is.EqualTo(7));
    }

    [Test]
    public async Task A_stop_posts_to_the_app_thread_when_the_app_has_one() {
        var thread = new SingleThread();
        var app = await thread.Run(() => ProbeApp.On(new LocalHost()).Run());

        var code = await Task.Run(() => {
            app.Stop(2);
            return app.Completion;
        });

        Assert.That(code, Is.EqualTo(2));
        Assert.That(thread.Ran, Is.GreaterThan(1));
    }

    sealed class StopsAtStart : App {
        protected override void OnStart() => Stop(7);
    }

    // A one-thread SynchronizationContext, as the main thread of Unity.
    sealed class SingleThread : SynchronizationContext {
        readonly System.Collections.Concurrent.BlockingCollection<(SendOrPostCallback, object?)> queue = [];

        public SingleThread() {
            var thread = new Thread(() => {
                SetSynchronizationContext(this);
                foreach (var (callback, state) in queue.GetConsumingEnumerable()) {
                    Ran++;
                    callback(state);
                }
            }) { IsBackground = true };
            thread.Start();
        }

        public int Ran { get; private set; }

        public override void Post(SendOrPostCallback d, object? state) => queue.Add((d, state));

        public Task<T> Run<T>(Func<T> work) {
            var done = new TaskCompletionSource<T>();
            Post(_ => done.SetResult(work()), null);
            return done.Task;
        }
    }
}
