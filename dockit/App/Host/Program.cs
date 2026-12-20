using System.CommandLine;
using DocKit.Features.Documents.Slices.NewDocument;
using DocKit.Features.Documents.Slices.SaveDocument;
using DocKit.Features.Library.Slices.ListLibrary;
using DocKit.Features.Relations.Slices.Backlinks;
using DocKit.Features.Relations.Slices.View;
using DocKit.Features.Render.Slices.RenderDocument;
using DocKit.Host;

// The dockit CLI. Each slice gives its own commands. The agent skills in agent/ call them.
var cli = new Cli();
var root = new RootCommand("DocKit spike: documents as data, built from blocks, templates and slots.");
root.Options.Add(cli.Store);

Command[] commands =
[
    ListLibraryCommand.Create(cli),
    NewDocumentCommand.Create(cli), .. SaveDocumentCommand.Create(cli),
    .. RenderDocumentCommand.Create(cli),
    BacklinksCommand.Create(cli), ViewCommand.Create(cli),
];
foreach (var c in commands) root.Subcommands.Add(c);

return root.Parse(args).Invoke();
