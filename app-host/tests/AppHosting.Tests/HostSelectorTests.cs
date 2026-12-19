namespace AppHosting.Tests;

using AppHosting.Hosts;

public class HostSelectorTests {
    static HostSelector Hosts(string[] args, List<string[]> given) => new HostSelector(args)
        .Add("console", rest => { given.Add(rest); return new ConsoleHost(rest); })
        .Add("pipe", rest => { given.Add(rest); return new PipeHost(); });

    [Test]
    public void The_host_option_selects_the_host_and_is_removed_from_the_arguments() {
        var given = new List<string[]>();

        var host = Hosts(["calc", "add", "--host", "pipe", "--a", "1"], given).Select();

        Assert.That(host, Is.TypeOf<PipeHost>());
        Assert.That(given[0], Is.EqualTo(new[] { "calc", "add", "--a", "1" }));
    }

    [Test]
    public void With_no_choice_the_first_host_runs() {
        var host = Hosts(["calc", "add"], []).Select();

        Assert.That(host, Is.TypeOf<ConsoleHost>());
    }

    [Test]
    public void An_unknown_host_names_the_hosts() {
        var error = Assert.Throws<InvalidOperationException>(() => Hosts(["--host=web"], []).Select());

        Assert.That(error!.Message, Does.Contain("console, pipe"));
    }
}
