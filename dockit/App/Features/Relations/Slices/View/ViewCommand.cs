using System.CommandLine;
using DocKit.Host;

namespace DocKit.Features.Relations.Slices.View;

// Prints the view as a text table: one line for each row, cells separated by " | ".
public static class ViewCommand
{
    public static Command Create(Cli cli)
    {
        var template = new Argument<string>("template");
        var where = new Option<string[]>("--where") { Description = "Filter, for example Status=draft or Effort>2" };
        var sort = new Option<string?>("--sort");
        var desc = new Option<bool>("--desc");
        var limit = new Option<int>("--limit") { DefaultValueFactory = _ => 50 };
        var c = new Command("view", "A table of the documents of one template.") { template, where, sort, desc, limit };
        c.SetAction(p => cli.Send(p,
            () => new ViewRequest(p.GetValue(template)!, p.GetValue(where), p.GetValue(sort), p.GetValue(desc), p.GetValue(limit)),
            r => string.Join(Environment.NewLine, r.Rows.Select(row => string.Join(" | ", row.Select(c => c ?? ""))).Prepend(string.Join(" | ", r.Columns)))));
        return c;
    }
}
