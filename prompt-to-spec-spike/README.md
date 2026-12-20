# Prompt to spec spike

A small CLI that turns a short intent into a spec. The spec has the shape of `code-patterns-spike/specs/ping.json`, so `code-patterns-spike` turns it into C# code. An LLM selects the patterns from a description of each pattern.

## Run

```bash
dotnet run -- intents/ping.json                  # writes specs/ping.json
dotnet run -- <intent.json> [spec.json] [namespace]   # defaults: specs/<intent file>, Demo
cd ../code-patterns-spike
dotnet run -- ../prompt-to-spec-spike/specs/ping.json out/Ping
dotnet build out/Ping                            # 0 errors
```

The CLI calls the local `claude` CLI (`claude -p`). It needs no API key. The build copies `patterns.json` to the output folder, so use `dotnet run` (not `--no-build`) after you change it.

An intent:

```json
{ "name": "Ping", "gives": "I send ping", "returns": "I get pong", "direction": "it logs each call" }
```

## Flow

```
intent.json ──► Selector ──────► Spec ──► spec.json ──► code-patterns-spike
 name, gives,    prompt: intent     feature, namespace,
 returns,        + patterns.json    reply, patterns
 direction       → claude -p
```

## Files

| File | Role |
|---|---|
| `Intent.cs` | The input: name, gives, returns, direction |
| `patterns.json` | Each pattern: name, what it needs, what it gives |
| `Selector.cs` | One prompt, one `claude -p` call, the selection |
| `Spec.cs` | The output record and its JSON file |
| `Program.cs` | CLI: load, select, write, print the gaps |

## Why an LLM selects

The intent is free text. A rule match on free text needs a map from words to patterns. That map is a hard-coded list of examples in another form. The LLM reads only `patterns.json`, so a new pattern needs only a new entry there. Its name must be in the Patterns table of `code-patterns-spike`. The LLM also gives the reply text and the parts of the intent that no pattern gives (`unmatched`).

## Results

| Intent | Patterns | Unmatched |
|---|---|---|
| `ping`: send ping, get pong, log each call | Request, Handler, Log, Reply | None |
| `greet`: send a name, get a hello | Request, Handler, Reply | None |
| `button`: a button opens a popup with names | None: no spec, exit 1 | Button, popup, list of names |

The code of each spec builds with 0 errors. No pattern gives UI, so the `button` intent gives no spec. The CLI prints the unmatched parts, so the missing patterns are visible.

An `unmatched` line is a part of the intent that no pattern gives. The CLI still writes the spec, so that part has no code. The selection and the reply text can change between runs, because an LLM selects.

Repeat test: 10 runs of `intents/ping.json` on 2026-12-03.

| Patterns | Reply | Runs |
|---|---|---|
| Request, Handler, Log, Reply | Pong | 6 |
| Request, Handler, Reply, Log | Pong | 4 |

`code-patterns-spike` gives the same code for both orders, and it builds with 0 errors.

The CLI changes the intent name to a C# name: `Send invoice` gives `SendInvoice`.

## Non-goals

- No validation of the intent or the answer. Reason: a spike.
- No coupling to the code of `code-patterns-spike`. Reason: its pattern set can change. Only the spec JSON and the pattern names are shared.
