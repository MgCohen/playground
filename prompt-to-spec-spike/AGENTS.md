# AGENTS.md

A spike: turn a short intent into a spec of pattern names. See `README.md`.

- Keep it small: one file for each role in the table of `README.md`.
- A new pattern is one entry in `patterns.json`. Its name must be in the Patterns table of `../code-patterns-spike/README.md`, else this CLI writes a spec that `code-patterns-spike` stops on.
- `needs` and `gives` are free text for the LLM. `needs` can name other patterns and the inputs that the pattern uses.
- Write in `gives` what `code-patterns-spike` writes, not what you want. The LLM selects by this text.
- Do not reference the code of `code-patterns-spike`. Share only the spec JSON shape.
- Run `dotnet run -- intents/ping.json`, then build the spec with `code-patterns-spike` (see `README.md`).
