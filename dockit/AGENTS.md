# DocKit spike: instructions for agents

Read `README.md` first. It gives the layout, the data model and the limits.

## Rules

- The app is an Umpire app (VSA pack). A new command is a new slice folder in `App/Features/<Feature>/Slices/<Slice>/`, with its request, response and handler. The handler derives from `DocKitHandler`, and it only reads the input, calls the domain and saves through the repository.
- The build runs the rule engine. A finding is a build error. Do not change `.umpireconfig` to hide a finding.
- No comments in C# code. One type in each file. Put the `using` directives inside the namespace.
- Domain rules go in `Domain/`. `Infrastructure/` holds only storage and library details. Documents load and save through `IRepository<Document, string>`.
- `Library` owns templates and blocks. `Documents` reads them only with `ReadLibraryCommand`.
- The plugin `App/Plugins/Cli/` holds only base types. It does not use a feature.
- Keep `State/` in git. The build writes it.
- Data is JSON in `store/`. Do not put a document, a block or a template in C# code.
- The index (`store/.index.db`) is a cache. Do not put it in git.
- Each change to a use case or a relation rule gets a test in `App/Tests/`.

## Commands

| Task | Command |
|---|---|
| Build | `dotnet build DocKit.slnx` (needs `GITHUB_TOKEN` for the Umpire feed, see README) |
| Test | `dotnet test DocKit.slnx` |
| Demo | `./demo.sh` |
| CLI | `dotnet run --project DocKit.csproj -- <command> --<option> <value>` |
