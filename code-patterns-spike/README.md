# Code patterns spike

A small CLI that composes C# code from patterns. It uses the model of the Vercel UI SDK: independent patterns write lines into named slots of one draft, and a renderer puts each slot at its place in a file. No AI runs in this code. An agent can write the spec (see `../prompt-to-spec-spike`).

## Run

```bash
dotnet run -- specs/ping.json                       # writes out/Ping/
dotnet build out/Ping                               # the generated code compiles
dotnet run -- specs/ping-no-log.json out/PingNoLog
dotnet run -- specs/ping-all.json out/PingAll       # all 6 patterns, two parts written by Event
```

Each run deletes the old `.cs` files of the output folder. It refuses a folder that holds another project. Use `out/` or a folder outside the project: the project compiles each other `.cs` file in its folder.

## Flow

```
spec.json ──► Composer ──► Draft (slots) ──► Renderer ──► .cs files
              checks names,    lines with        checks slots,
              runs each        pattern, part,    slot → place
              pattern          slot, order       in a template
```

## Spec

```json
{
  "feature": "Ping",
  "namespace": "Demo",
  "reply": "Pong",
  "patterns": ["Request", "Handler", "Log", "Reply"]
}
```

`feature` and each part of `namespace` must be made of letters, digits and `_`. The spike does not reject C# keywords. `patterns` must have one or more names. An unknown key stops the run. Bad JSON stops the run with a message. `reply` is used only by the `Reply` pattern. Pattern names are case-sensitive.

## Files

| File | Role | UI SDK term |
|---|---|---|
| `Spec.cs` | The input and its checks | Usage (the JSX) |
| `Pattern.cs` | `IPattern`: `Name`, `Requires`, `Apply(spec, slots)` | Behavior contract |
| `Patterns.cs` | The 6 patterns and the `Catalog` | Behaviors |
| `Draft.cs` | All lines, each with its pattern, part, slot and order | Store |
| `Composer.cs` | Checks the names and the requires, then applies each pattern | Kernel |
| `Renderer.cs` | `Templates`: for each part, its slots, its one-line slots and its template | `createParts` and the adapter |
| `Program.cs` | CLI: load, compose, render, print the trace, write the files | Entry |

## Parts and slots

| Part | File | Slots | One line only | Required |
|---|---|---|---|---|
| `Request` | `<Feature>Request.cs` | `types` | none | `types` |
| `Event` | `<Feature>Event.cs` | `types` | none | `types` |
| `Handler` | `<Feature>Handler.cs` | `usings`, `ctor`, `method`, `body`, `return` | `method`, `return` | `method` |

The renderer stops with a message if a pattern writes a part with no template, a slot that the part does not have, or a second line into a one-line slot. It also stops if a part has no line in a required slot, or if a template does not print a line. It does not drop a line without a message.

Places in the handler file: `usings` at the top, `ctor` as the primary constructor of the class, `method` as the one method, `body` and then `return` inside that method.

Defaults: with no `return` line, the handler throws `System.NotImplementedException`. With no `ctor` line, the class has no constructor. The usings are distinct and sorted. The constructor parameters are distinct, and two parameters with the same name stop the run.

## Patterns

| Pattern | Requires | Writes |
|---|---|---|
| `Request` | none | `Request.types`: `<F>Request(string Text)` and `<F>Response(string Text)` |
| `Handler` | `Request` | `Handler.method`: `Handle(<F>Request request)` |
| `Log` | `Handler` | `Handler.usings`, `Handler.ctor` (`TextWriter log`), `Handler.body` (one log line) |
| `Reply` | `Request`, `Handler` | `Handler.return`: the response with the reply text |
| `Event` | `Request`, `Handler` | `Event.types` (the event record), `Handler.usings`, `Handler.ctor` (`publish`), `Handler.body` |
| `Validate` | `Request`, `Handler` | `Handler.usings`, `Handler.body` with `Order.First`: throws `ArgumentException` if `Text` is empty |

A pattern does not call the other patterns. It knows part and slot names, and it names the patterns it requires. The composer stops with a message for a missing required pattern, an unknown name, or a name that occurs two times.

Names that patterns share: the handler parameter is `request`, the request field is `Text`, and the event record of `Event` is `<F>Happened`. A pattern that uses them requires the pattern that gives them.

## Order rule

Each line has an order number: `Order.First` (-100), `Order.Normal` (0, the default) or `Order.Last` (100). A slot sorts its lines by that number, then by pattern name. The order of the patterns in the spec has no effect on the output. This includes the body lines and the constructor parameters. A pattern whose line must come before or after other lines uses `Order.First` or `Order.Last`. Example: `Validate` writes its body line with `Order.First`, so it is always the first body line.

## Add a pattern

```csharp
public sealed class TrimPattern : IPattern
{
    public string Name => "Trim";

    public IReadOnlyList<string> Requires => ["Request", "Handler"];

    public void Apply(Spec spec, Slots slots) =>
        slots.Add("Handler", "body", "request = request with { Text = request.Text.Trim() };", Order.First);
}
```

1. Add a class that implements `IPattern` to `Patterns.cs`.
2. In `Apply`, call `slots.Add(part, slot, text, order)` for each line. `order` is optional.
3. List each pattern whose names or slots you use in `Requires`.
4. Add the class to `Catalog.All`.
5. Add a spec to `specs/` that uses it.

To add a part, add one entry to `Renderer.Templates`:

```csharp
["Dto"] = new(Slots: ["types", "mapping"], SingleSlots: [], RequiredSlots: ["types"], Render: Dto),
```

The render function is `string Dto(Spec spec, Draft draft)`. It reads a slot with `draft.Slot("Dto", "types")`. The render function must print each slot. The file name is `<Feature><Part>.cs`. A render function can read the slots of other parts.

## Limits

- A pattern cannot wrap the line of another pattern. For example, a cache cannot put "compute, store, return" around `Reply`.
- The spike finds a clash of constructor parameter names, but not other name clashes, for example two body lines that declare the same local variable. The C# compiler finds them.
- No optional dependency: a pattern cannot say "use Log if Log is in the spec". It can read `spec.Patterns`, but nothing checks this.
- No options for each pattern: `reply` is a field of the whole spec.
- No tests, no agent call.
