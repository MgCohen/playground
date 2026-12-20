# Code patterns spike v2: ports and an operation model

A small CLI that composes C# code from patterns. Version 1 (`../code-patterns-spike`) let each pattern write text lines into named slots of a host file. Version 2 removes that coupling. A pattern now declares ports (what it needs and what it gives) and adds typed steps to one operation model. The host pattern decides the file shape. No AI runs in this code.

## What changed from v1

| Problem in v1 | v1 cause | v2 answer |
|---|---|---|
| Log works only if a variable `request` exists | Text repeats a name | `operation.Input` is a value. The renderer gives it its name. |
| Log depends on `Handler` | Log writes to `Handler.body` | Log needs the ports `host` and `input`. Any host and any input pattern fit. |
| Log needs a constructor | Log writes to `Handler.ctor` | `operation.Need<T>()` asks for a service. The host selects the place: constructor (`Handler`) or method parameter (`Function`). |
| No pattern can wrap another pattern | Slots are flat lists | `operation.Around(next => ...)` wraps all inner steps. See `Cache`. |
| Two patterns can declare the same local | Names are text | The renderer gives each local a free name (`result`, `result2`). |
| `Requires` names other patterns | Names of patterns | Patterns name ports, not patterns. |

## Run

```bash
dotnet run -- specs/ping.json out/ping                 # Request + Handler + Log + Reply
dotnet run -- specs/ping-function.json out/function    # the same, with the Function host
dotnet run -- specs/ping-all.json out/all              # 7 patterns, with Cache around the result
dotnet build out/all                                    # the generated code compiles
dotnet run -- --catalog                                 # name, summary, needs and gives of each pattern, as JSON
```

The spec format is the same as in v1, so the specs of `../prompt-to-spec-spike` still work:

```json
{ "feature": "Ping", "namespace": "Demo", "reply": "Pong", "patterns": ["Request", "Handler", "Log", "Reply"] }
```

| Key | Required | Rule |
|---|---|---|
| `feature` | yes | A C# name. It is the first part of each generated type and file name. |
| `namespace` | yes | C# names with dots. No keywords. |
| `reply` | only for `Reply` | The reply text. `Lit` escapes it. |
| `patterns` | yes | One or more names from the catalog, each one time. The order has no effect. An unknown key in the spec stops the run. |

`Generated.csproj` is a library. To run the generated code, add a `ProjectReference` to it from a console app.

## Flow

```
spec.json
  │
  ▼
Composer ── 1. find the patterns, stop for a duplicate
  │         2. ports: each need has one giver in the spec
  │         3. Contract phase: records, input, output, host
  │         4. Apply phase: needs, steps, result
  │         5. each pattern used exactly its declared ports
  ▼
Model ── input, output, records, needs, steps, result, host
  │
  ▼
Renderer ── sort the steps, fold them around the result,
            name each value, check the field types,
            check that no pattern wrote a name as text,
            collect the usings, call the host render
  │
  ▼
.cs files
```

## Ports

A port is a name for something that one pattern gives and other patterns use.

| Port | Given by | Meaning |
|---|---|---|
| `host` | `Handler`, `Function` | A pattern that writes the operation file |
| `input` | `Request` | The input value of the operation |
| `input.<Field>` | `Request` (`input.Text`) | One field of the input record |
| `output.<Field>` | `Request` (`output.Text`) | One field of the output record |
| `output` | `Request` | The output type of the operation |
| `result` | `Reply` | The value that the operation returns |

Rules:

- Each port has one giver in a spec. Two givers stop the run.
- Each need of a pattern must have a giver in the spec. Else the run stops and names the catalog patterns that give it.
- A pattern must use each port that it lists, and list each port that it uses. The model checks this at each call.

## Patterns

| Pattern | Needs | Gives | Adds |
|---|---|---|---|
| `Request` | | `input`, `input.Text`, `output`, `output.Text` | Records `<F>Request(string Text)` and `<F>Response(string Text)` |
| `Handler` | `input`, `output` | `host` | A class. Each need is a constructor parameter. |
| `Function` | `input`, `output` | `host` | A static class with one static method. Each need is a method parameter. |
| `Log` | `host`, `input` | | Need `TextWriter`. Step before: write the input. |
| `Reply` | `host`, `input.Text`, `output`, `output.Text` | `result` | Result: a new output with `Text` = the reply text and the input text |
| `Event` | `host`, `input.Text` | | Record `<F>Happened`. Need `Action<<F>Happened>`. Step before: publish. |
| `Validate` | `host`, `input.Text` | | Step before, `Order.First`: throw if the text is empty |
| `Cache` | `host`, `input`, `output` | | Need `Dictionary<input, output>`. Step around, `Order.Last`: return a kept output, else run the inner steps and keep the output. |

With no `result`, the operation throws `NotImplementedException`.

## The pattern API

```csharp
public sealed class LogPattern : Pattern
{
    public override string Name => "Log";
    public override string Summary => "Writes the input of each call to a TextWriter.";
    public override IReadOnlyList<string> Needs => [Ports.Host, Ports.Input];

    public override void Apply(Spec spec, Operation operation)
    {
        var log = operation.Need(TypeRef.Of<TextWriter>(), "log");
        operation.Before([new Do(Code.Of($"{log}.WriteLine({operation.Input})"))]);
    }
}
```

| Member | Phase | Port | Use |
|---|---|---|---|
| `contract.Record(name, fields)` | Contract | | Declare a record |
| `contract.Accepts(record, hint)` | Contract | gives `input`, `input.<each field>` | Make a record the input |
| `contract.Returns(type)` | Contract | gives `output` | Make a type the output |
| `contract.Host(render)` | Contract | gives `host`, uses `input`, `output` | `render` is a `Func<HostView, string>` that writes the operation file. See the host example. |
| `operation.Input`, `InputType` | Apply | uses `input` | The input value and its type |
| `operation.InputField(name, type)` | Apply | uses `input.<name>` | One field of the input |
| `operation.OutputField(value, name, type)` | Apply | uses `output.<name>` | One field of an output value, for example the `result` of `After` |
| `operation.Output` | Apply | uses `output` | The output type |
| `operation.NewOutput(fields)` | Apply | uses `output`, `output.<each field>` | Code that makes the output record. Each record field must have a `FieldValue`, else the run stops. |
| `operation.Need(type, hint)` | Apply | uses `host` | A service. Needs with the same type and the same hint share one value. |
| `operation.Local(type, hint)` | Apply | | A local value |
| `operation.Before(stmts, order)` | Apply | uses `host` | Statements before the inner steps |
| `operation.Around(next => stmts, order)` | Apply | uses `host` | Statements that use `next` one time: the value of the inner steps |
| `operation.After(result => stmts, order)` | Apply | uses `host`, `output` | Statements after the inner steps, with the result value. Do not return: the renderer adds `var result = ...` and `return result`. |
| `operation.Result(code)` | Apply | gives `result` | The value of the innermost step. Call it one time. |
| `operation.Record(name, fields)` | Apply | | A record that only this pattern uses |

Code is a template with holes. `Code.Of($"...")` accepts only a `Value`, a `FieldRef`, a `TypeRef`, a `Code` or a `Lit` in a hole. A string in a hole does not compile. `Lit.Of(text)` writes a C# string literal with escapes. Put each type in a hole as `TypeRef.Of<T>()`: the renderer adds its `using` only then.

| Statement | Writes |
|---|---|
| `new Do(code)` | `code;` |
| `new Let(local, code)` | `var local = code;` |
| `new Return(code)` | `return code;` |
| `new If(condition, [statements])` | `if (condition) { statements }` |

A pattern that gives the input and the output overrides `Gives` and `Contract`. This is `Request`:

```csharp
public override IReadOnlyList<string> Gives => [Ports.Input, Ports.InputField("Text"), Ports.Output, Ports.OutputField("Text")];

public override void Contract(Spec spec, Contract contract)
{
    var request = contract.Record($"{spec.Feature}Request", new Field("Text", TypeRef.String));
    var response = contract.Record($"{spec.Feature}Response", new Field("Text", TypeRef.String));
    contract.Accepts(request, "request");
    contract.Returns(response);
}
```

A pattern that gives the result builds the output with `NewOutput`. This is `Reply`:

```csharp
public override IReadOnlyList<string> Needs => [Ports.Host, Ports.InputField("Text"), Ports.Output, Ports.OutputField("Text")];
public override IReadOnlyList<string> Gives => [Ports.Result];

public override void Apply(Spec spec, Operation operation)
{
    var text = operation.InputField("Text", TypeRef.String);
    operation.Result(operation.NewOutput(new FieldValue("Text", Code.Of($"{Lit.Of(spec.Reply + ": ")} + {text}"))));
}
```

A host pattern writes the file from a `HostView`. This is `Handler`:

```csharp
public override IReadOnlyList<string> Needs => [Ports.Input, Ports.Output];
public override IReadOnlyList<string> Gives => [Ports.Host];

public override void Contract(Spec spec, Contract contract) =>
    contract.Host(view => $$"""
        {{view.UsingBlock}}namespace {{view.Namespace}};

        public sealed class {{view.Feature}}Handler{{(view.Needs.Count == 0 ? "" : $"({string.Join(", ", view.Needs)})")}}
        {
            public {{view.Output}} Handle({{view.Input}})
            {
                {{view.BodyAt("        ")}}
            }
        }

        """);
```

| `HostView` member | Type | Value |
|---|---|---|
| `UsingBlock` | `string` | The `using` lines and one empty line, or empty |
| `Namespace`, `Feature` | `string` | From the spec |
| `InputType`, `InputName`, `Input` | `string` | `PingRequest`, `request`, `PingRequest request` |
| `Output` | `string` | The output type |
| `Needs` | `IReadOnlyList<string>` | One `Type name` text for each need, for example `TextWriter log` |
| `BodyAt(indent)` | `string` | The body lines. Each line except the first starts with `indent`. |

| Helper | Use |
|---|---|
| `new Field(name, type)` | One field of a record declaration |
| `new FieldValue(name, code)` | The value of one output field in `NewOutput` |
| `TypeRef.String`, `TypeRef.Of<T>()` | A type. Its namespace becomes a `using`. |
| `TypeRef.Of(typeof(X<>), argument)` | A generic type with its arguments, for example `Action<PingHappened>` |
| `Ports.InputField(name)`, `Ports.OutputField(name)` | The port names `input.<name>` and `output.<name>` |

`After` is an around step that keeps the inner value in a local `result`. The trace shows it as `after`.

## Order rule

Each step has an order: `Order.First` (-100), `Order.Normal` (0) or `Order.Last` (100). The renderer sorts the steps by order, then by pattern name. A lower order is an outer step. The order of the patterns in the spec has no effect on the output.

An `After` step with `Order.Normal` sorts by pattern name among the other `Normal` steps. Thus it can be outside a `Before` step. Give it `Order.Last` to put it next to the result.

The renderer folds the steps from the inner step to the outer step:

- A before step puts its statements in front of the inner statements.
- An around step replaces `next` with the inner value. If the inner steps are more than one `return`, the renderer moves them into a local function `inner()`.

## Names and checks

- The renderer names the input first, then the needs, then the locals. A taken name gets a number: `result2`.
- Needs with the same type and the same hint share one value. Example: `Log` and a second pattern that both ask `Need(TypeRef.Of<TextWriter>(), "log")` get one parameter `log`. A need with the hint `"audit"` gets its own parameter `audit`.
- Two around steps nest. If the inner steps are more than one `return`, each level adds a local function: `inner`, `inner2`.
- A pattern that writes a known name as text (for example `request` in a template) stops the run. Use the value.
- A field read with a type that is not the type of the record field stops the run.
- A name or a hint that is not a C# name, or that is a keyword, stops the run.
- A type gets its full name if its short name is not unique: two used types with the same short name (`System.Threading.Timer` and `System.Timers.Timer`), or a type with the same name in another imported namespace of the .NET shared framework. `FrameworkTypes` reads the public types of the shared framework one time.
- `Accepts`, `Returns`, `Host` and `Result` can be called one time. A second call stops the run.
- An exception in a pattern stops the run with a message that names the pattern and the phase.
- Two records with the same name stop the run. A record with two fields of the same name, or a field with the name of its record, stops the run.
- `OutputField` stops the run if its value is not of the output type.
- A `Let` must declare a value from `operation.Local`. A `Let` of a need or of the input stops the run.
- A null statement, or a null value in a hole, stops the run with the name of the pattern. Two generated files with the same name stop the run.
- The records of a pattern go to `<F><Pattern>.cs`, for example `PingRequest.cs` and `PingEvent.cs`. The records of a host pattern go to `<F><Host>Types.cs`, next to the host file `<F><Host>.cs`.
- The CLI writes each error as one line and exits with 1. It does not show a stack trace.

## Files

| File | Role |
|---|---|
| `Spec.cs` | The input and its checks (same as v1) |
| `Code.cs` | `TypeRef`, `Value`, `FieldRef`, `Lit`, `Code` and its handler, the statements |
| `Model.cs` | `Pattern`, `Ports`, `Order`, `Model`, `Contract`, `Operation`, `HostView`, names |
| `Patterns.cs` | The 8 patterns and the `Catalog` |
| `Composer.cs` | Port checks, the two phases, the declared-port check |
| `FrameworkTypes.cs` | The public type names of the .NET shared framework, for the full-name rule |
| `Renderer.cs` | The fold, the names, the checks, the usings, the record files and the host file |
| `Program.cs` | CLI: compose, render, print the trace, write the files; `--catalog` |

## Add a pattern

1. Add a class that inherits `Pattern` to `Patterns.cs`.
2. List the ports that it uses in `Needs` and the ports that it gives in `Gives`.
3. Give records, the input, the output or a host in `Contract`. Add needs, steps or the result in `Apply`.
4. Write names only through values: `operation.Input`, `operation.Need(...)`, `operation.Local(...)`.
5. Add the class to `Catalog.All` and a spec to `specs/`.

## Limits

- One operation for each spec. There is no second handler and no call between operations.
- The order of a step is fixed in its pattern. A spec cannot put `Log` inside `Cache`.
- Options are spec-wide: `reply` is a field of the whole spec.
- An expression is a template with holes. The renderer does not parse it. The C# compiler finds a type error inside an expression.
- The text-name check finds a known name in a template. It does not find a name that no value has yet, for example a hard-coded `Console`. A type written as text gets no `using`.
- The renderer does not know if a local has a declaration. A `Local` with no `Let`, or two `Let`s on one local, is a compile error.
- Statements are only `Do`, `Let`, `Return` and `If`. A loop or a `try` must be text in a `Do`.
- Steps with the same order sort by pattern name. A rename of a pattern can change the output.
- Example of a fixed order: `Log` (`Normal`) is outside `Cache` (`Last`), so a cache hit also writes a log line. A spec cannot move `Log` inside `Cache`.
- Each output is the project `Generated.csproj`. One app cannot reference two outputs, because their assembly names are the same.
- A record name can clash with the class name of the host. The C# compiler finds it.
- An around step with no `return` is a compile error, not a message.
- With no `result`, an `After` step writes code after a `throw` that never runs. It compiles.
- A failed run does not change the output folder. The files of an earlier run stay.
- A host template is text. A host cannot add a `using`, and a parameter that the host adds itself is not in the name check.
- The scope of a step does not change with its kind. If one pattern calls `After` before `Before`, a `Let` of the before step can go into the local function `inner()`, and the after step cannot see it.
- The text-name check sees all names of the operation. Text such as the lambda `item => ...` stops the run if another pattern has a value named `item`. Lambdas can only be text.
- Full names have no `global::`. A namespace part with the name of a used type or namespace (`System`, `Demo.Timer`, `System.Timers.App`), or a record named `System`, can make a name bind to the wrong type or fail to compile.
- The renderer does not compare value names with type names or with the member names of the host. A need with the hint `DateTime` or `Handle` can fail to compile.
- A record field can have the name of an `object` member, for example `ToString`. The C# compiler finds it.
- A host that does not write `view.BodyAt(...)` drops all steps with no message.
- The full-name rule knows only the .NET shared framework. The generated project has no package references.
- `Validate`, `Event` and `Reply` read the field `Text`. They do not work with an input that has no `Text` field. Patterns have no options for each use.
- The CLI deletes all `.cs` files of the output folder, if the folder has no other project.
- Needs with the same type and hint are shared, also between patterns that do not know each other. Use a specific hint for a service that must not be shared.
