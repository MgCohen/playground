using System.CommandLine;
using DocKit.Host;

namespace DocKit.Features.Library.Slices.ListTemplates;

public static class ListTemplatesCommand
{
    public static Command Create(Cli cli)
    {
        var c = new Command("templates", "List the templates, with properties and slots.");
        c.SetAction(p => cli.Send(p, () => new ListTemplatesRequest()));
        return c;
    }
}
