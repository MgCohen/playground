# DocKit spike: instructions for agents

Read `README.md` first. It gives the layout, the data model and the limits.

## Rules

- Keep the VSA shape: a new command is a new slice folder in `App/Features/<Feature>/Slices/<Slice>/`, with its request, response and handler.
- A plugin in `App/Plugins/` does not use a feature. A feature can use plugins.
- Data is JSON in `store/`. Do not put a document, a block or a template in C# code.
- The index (`store/.index.db`) is a cache. Do not put it in git.
- Each change to a use case or a relation rule gets a test in `App/Tests/`.

## Commands

| Task | Command |
|---|---|
| Build | `dotnet build DocKit.slnx` |
| Test | `dotnet test DocKit.slnx` |
| Demo | `./demo.sh` |
| CLI | `dotnet run --project DocKit.csproj -- <command>` |
