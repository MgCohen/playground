namespace AppHosting.Tests;

using Calculator.Full;

// Host selection: the build gives the hosts, APPHOST_HOST selects one. It does not guess.
public class SelectionTests {
    static readonly HostOption Console = new("Console", _ => new LocalHost());
    static readonly HostOption Web = new("Web", _ => new LocalHost());

    [Test]
    public void The_name_selects_the_host_in_any_case() {
        Assert.That(HostOption.Select([Console, Web], "web", out _), Is.SameAs(Web));
    }

    [Test]
    public void One_host_needs_no_name() {
        Assert.That(HostOption.Select([Console], null, out _), Is.SameAs(Console));
    }

    [Test]
    public void Several_hosts_and_no_name_is_an_error() {
        Assert.That(HostOption.Select([Console, Web], "", out var error), Is.Null);
        Assert.That(error, Does.Contain(AppBuilder.HostVariable).And.Contain("Console, Web"));
    }

    [Test]
    public void A_host_that_is_not_in_the_artifact_is_an_error() {
        Assert.That(HostOption.Select([Console], "mcp", out var error), Is.Null);
        Assert.That(error, Does.Contain("'mcp'").And.Contain("Console"));
    }

    [Test]
    public async Task A_failed_selection_exits_with_2() {
        Assert.That(await AppBuilder<CalculatorApp>.Create([], "mcp", [Console]).Run(), Is.EqualTo(2));
    }

    [Test]
    public async Task The_selected_host_runs_the_app() {
        var console = new HostOption("Console", args => new Hosts.ConsoleHost(args));
        string[] args = ["calc", "add", "--a", "2", "--b", "3"];
        Assert.That(await AppBuilder<CalculatorApp>.Create(args, "console", [console]).Run(), Is.EqualTo(0));
    }

    [Test]
    public void The_build_registers_the_hosts_of_the_manifest() {
        System.Runtime.CompilerServices.RuntimeHelpers.RunModuleConstructor(typeof(CalculatorApp).Module.ModuleHandle);
        Assert.That(AppBuilder.Hosts.Select(host => host.Name), Is.EquivalentTo(new[] { "Console", "Pipe", "Web", "Mcp" }));
    }
}
