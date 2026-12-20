using System.CommandLine;
using DocKit.Host;

namespace DocKit.Features.Documents.Slices.GetField;

public static class GetFieldCommand
{
    public static Command Create(Cli cli)
    {
        var address = new Argument<string>("address") { Description = "doc#slot.path, doc#props.Name, doc#title or doc" };
        var c = new Command("get", "Get one field, in token form.") { address };
        c.SetAction(p => cli.Send(p, () => new GetFieldRequest(p.GetValue(address)!)));
        return c;
    }
}
