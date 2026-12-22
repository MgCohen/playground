namespace AppHosting.Tests;

using System.IO.Pipelines;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AppHosting.Hosts;
using Calculator.Full;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

// One library, one descriptor, five hosts.
[NonParallelizable]
public class HostTests {
    static readonly TimeSpan Wait = TimeSpan.FromSeconds(10);

    [TestCase(new[] { "calc", "add", "--a", "2", "--b", "3" }, 0, "5")]
    [TestCase(new[] { "calc", "divide", "--a", "1", "--b", "0" }, 1, "")]
    [TestCase(new[] { "nope" }, 2, "")]
    public async Task Console_runs_one_operation_and_gives_its_exit_code(string[] args, int code, string text) {
        var output = new StringWriter();
        var error = new StringWriter();

        var exit = await AppBuilder<ProbeApp>.WithHost(new ConsoleHost(output, error), args).Run().Completion.WaitAsync(Wait);

        Assert.That(exit, Is.EqualTo(code));
        Assert.That(output.ToString().Trim(), Is.EqualTo(text));
        Assert.That(error.ToString(), code == 0 ? Is.Empty : Is.Not.Empty);
    }

    [Test]
    public async Task Console_help_lists_the_operations_from_the_metadata() {
        var output = new StringWriter();

        await AppBuilder<ProbeApp>.WithHost(new ConsoleHost(output), ["help"]).Run().Completion.WaitAsync(Wait);

        Assert.That(output.ToString(), Does.Contain("calc add --a <Double> --b <Double>"));
        Assert.That(output.ToString(), Does.Contain("Adds two numbers."));
    }

    [Test]
    public async Task Pipe_answers_each_line_and_stops_at_the_end_of_the_input() {
        var input = new StringReader("""
            {"id":1,"operation":"calc/add","values":{"a":2,"b":3}}
            {"id":2,"operation":"calc/divide","values":{"a":1,"b":0}}
            {"id":3,"operation":"$operations"}
            not json
            """);
        var output = new StringWriter();

        var exit = await AppBuilder<ProbeApp>.WithHost(new PipeHost(input, output)).Run().Completion.WaitAsync(Wait);
        var lines = output.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => JsonDocument.Parse(l).RootElement).ToList();

        Assert.That(exit, Is.EqualTo(0));
        Assert.That(lines[0].GetProperty("value").GetDouble(), Is.EqualTo(5));
        Assert.That(lines[1].GetProperty("error").GetProperty("code").GetString(), Is.EqualTo(Errors.Failed));
        Assert.That(lines[2].GetProperty("value").GetArrayLength(), Is.EqualTo(7));
        Assert.That(lines[3].GetProperty("error").GetProperty("code").GetString(), Is.EqualTo(Errors.NotValid));
    }

    [Test]
    public async Task Web_maps_each_operation_and_its_errors() {
        var host = new WebHost();
        await using var app = AppBuilder<ProbeApp>.WithHost(host, ["--urls", "http://127.0.0.1:0"]).Run();
        using var http = new HttpClient { BaseAddress = new Uri(host.Urls[0]) };

        var add = await http.PostAsJsonAsync("/api/calc/add", new { a = 2, b = 3 });
        var query = await http.PostAsync("/api/calc/subtract?a=5&b=2", null);
        var read = await http.GetAsync("/api/calc/history");
        var wrongMethod = await http.GetAsync("/api/calc/add?a=1&b=2");
        var list = await http.GetFromJsonAsync<JsonElement>("/api");
        var missing = await http.PostAsync("/api/nope", null);
        var invalid = await http.PostAsync("/api/calc/add?a=1", null);
        var failed = await http.PostAsync("/api/calc/divide?a=1&b=0", null);

        Assert.That(await add.Content.ReadAsStringAsync(), Is.EqualTo("5"));
        Assert.That(await query.Content.ReadAsStringAsync(), Is.EqualTo("3"));
        Assert.That(read.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(wrongMethod.StatusCode, Is.EqualTo(HttpStatusCode.MethodNotAllowed));
        Assert.That(wrongMethod.Content.Headers.Allow, Is.EqualTo(new[] { "POST" }));
        Assert.That(list.GetArrayLength(), Is.EqualTo(7));
        Assert.That(missing.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(invalid.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(failed.StatusCode, Is.EqualTo(HttpStatusCode.InternalServerError));
    }

    [Test]
    public async Task Mcp_gives_each_operation_as_a_tool() {
        var toServer = new Pipe();
        var toClient = new Pipe();
        await using var app = AppBuilder<ProbeApp>.WithHost(new McpHost(toServer.Reader.AsStream(), toClient.Writer.AsStream())).Run();
        await using var client = await McpClient.CreateAsync(new StreamClientTransport(toServer.Writer.AsStream(), toClient.Reader.AsStream()));

        var tools = await client.ListToolsAsync();
        var add = await client.CallToolAsync("calc_add", new Dictionary<string, object?> { ["a"] = 2, ["b"] = 3 });
        var divide = await client.CallToolAsync("calc_divide", new Dictionary<string, object?> { ["a"] = 1, ["b"] = 0 });

        Assert.That(tools.Select(t => t.Name), Does.Contain("calc_add").And.Contain("notes_list"));
        Assert.That(tools.Single(t => t.Name == "calc_add").JsonSchema.GetProperty("required").GetArrayLength(), Is.EqualTo(2));
        Assert.That(tools.Single(t => t.Name == "notes_list").ProtocolTool.Annotations?.ReadOnlyHint, Is.True);
        Assert.That(tools.Single(t => t.Name == "calc_add").ProtocolTool.Annotations?.ReadOnlyHint, Is.False);
        Assert.That(((TextContentBlock)add.Content[0]).Text, Is.EqualTo("5"));
        Assert.That(divide.IsError, Is.True);
    }

    [Test]
    public async Task Local_needs_only_the_app() {
        await using var app = AppBuilder<ProbeApp>.WithHost(new LocalHost()).Run();

        var result = await app.SendAsync(new Ping("x"));

        Assert.That(result.Value.Text, Is.EqualTo("pong x"));
    }
}
