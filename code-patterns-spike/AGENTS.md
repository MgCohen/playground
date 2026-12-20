# AGENTS.md

A spike: compose C# code from independent patterns that write into named slots. See `README.md`.

- Keep it small: one file for each role in the table of `README.md`.
- A new pattern is one class in `Patterns.cs` and one entry in `Catalog`. It writes only part and slot names, and lists the patterns it requires in `Requires`. See "Add a pattern" in `README.md`.
- A new slot or a new part changes `Renderer.Templates`: list the slot, mark it one-line if only one pattern may write it, and give it a place in the template.
- An error for a bad spec or a bad pattern is an `InvalidOperationException` with a message. Do not drop a line without a message.
- Run each spec in `specs/`, then `dotnet build` its output. All must have 0 errors.
