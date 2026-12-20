# AGENTS.md

A spike: compose C# code from independent patterns that declare ports and add typed steps to one operation model. See `README.md`.

- Keep it small: one file for each role in the "Files" table of `README.md`.
- A new pattern is one class in `Patterns.cs` and one entry in `Catalog`. It names ports, never other patterns.
- A pattern writes a name only through a value (`Input`, `Need`, `Local`). It never writes the name of a value as text.
- A pattern lists each port that it uses in `Needs` and each port that it gives in `Gives`. The model checks both.
- An error for a bad spec or a bad pattern is an `InvalidOperationException` with a message that names the pattern and the fix.
- Run each spec in `specs/`, then `dotnet build` its output. All must have 0 warnings and 0 errors.
