namespace AppHosting.Tests;

using System.Net.Http.Json;
using System.Text.Json;
using AppHosting.Hosts;

// The message integration: one command type (Ping) reaches each host and the local send, with no other definition.
[NonParallelizable]
public class MessageTests {
    static readonly TimeSpan Wait = TimeSpan.FromSeconds(10);

    [Test]
    public async Task Local_sends_the_command_and_gets_the_typed_response() {
        await using var app = ProbeApp.On(new LocalHost()).Run();

        Result<Pong> pong = await app.SendAsync(new Ping("ann"));

        Assert.That(pong.Value, Is.EqualTo(new Pong("pong ann")));
    }

    [TestCase("tests/ping")]
    [TestCase("ping")]
    public async Task Local_sends_the_command_by_its_key(string key) {
        await using var app = ProbeApp.On(new LocalHost()).Run();

        var result = await app.SendAsync(Operation.Of(key, ("name", "bo")));

        Assert.That(result.Value, Is.EqualTo(new Pong("pong bo")));
    }

    [Test]
    public async Task Console_runs_the_command() {
        var output = new StringWriter();

        var exit = await AppBuilder<ProbeApp>.WithHost(new ConsoleHost(output, new StringWriter()), ["tests", "ping", "--name", "bo"])
            .Run().Completion.WaitAsync(Wait);

        Assert.That(exit, Is.EqualTo(0));
        Assert.That(output.ToString(), Does.Contain("pong bo"));
    }

    [Test]
    public async Task Pipe_runs_the_command() {
        var input = new StringReader("""{"id":1,"operation":"ping","values":{"name":"bo"}}""");
        var output = new StringWriter();

        await AppBuilder<ProbeApp>.WithHost(new PipeHost(input, output)).Run().Completion.WaitAsync(Wait);
        var line = JsonDocument.Parse(output.ToString()).RootElement;

        Assert.That(line.GetProperty("value").GetProperty("text").GetString(), Is.EqualTo("pong bo"));
    }

    [Test]
    public async Task Web_runs_the_command_and_a_missing_value_is_a_bad_request() {
        var host = new WebHost();
        await using var app = AppBuilder<ProbeApp>.WithHost(host, ["--urls", "http://127.0.0.1:0"]).Run();
        using var http = new HttpClient { BaseAddress = new Uri(host.Urls[0]) };

        var pong = await http.PostAsJsonAsync("/api/tests/ping", new { name = "bo" });
        var missing = await http.PostAsJsonAsync("/api/tests/ping", new { });

        Assert.That((await pong.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("text").GetString(), Is.EqualTo("pong bo"));
        Assert.That(missing.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.BadRequest), await missing.Content.ReadAsStringAsync());
    }
}
