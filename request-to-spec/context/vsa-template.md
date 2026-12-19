# Repository: vsa-template (Umpire framework and engine, C#)

## Module catalog

| ID | Path | Content |
|---|---|---|
| kernel-messages | src/framework/Kernel/Messages, src/framework/Components/Messages | Message bus: handlers, presenters, behaviours, registration |
| kernel-core | src/framework/Kernel | App kernel: modules, scan, services, hosts |
| architecture | src/architecture | Architecture definitions, concepts, rules, tags |
| engine-build | src/engine/Entries, src/engine/Definition | Engine run from the MSBuild hook; writes State files each build |
| engine-facts | src/engine/App/Plugins/Facts | Facts of DLLs and PDBs; BinReader, package and source folders |
| engine-state | */State/ | Checked-in state files (definitions JSON) that the build writes |
| tooling-cli | src/tooling | Umpire CLI and templates |
| packages | src/packages | NuGet packages of the framework |
| engine-tests | tests/Engine.Tests | Tests of the engine |
| rules-tests | tests/Rules.Tests | Tests of the rules and the sample apps (Lamp) |
| ci | .github/workflows | CI and publish workflows |
| docs | docs/ | Documents: testing, design, work loop |
