namespace AppHosting.Hosts;

using System.Globalization;
using System.Text;
using System.Text.Json;

// Writes help, errors and results as text. A simple value is its text; another value is indented JSON.
sealed class ConsoleOutput(TextWriter output, TextWriter error) {
    static readonly JsonSerializerOptions Indented = new(OperationJson.Options) { WriteIndented = true };

    public void Help(IReadOnlyList<OperationInfo> operations) {
        var text = new StringBuilder("Operations:\n");
        foreach (var operation in operations) {
            var values = string.Join(" ", operation.Parameters.Select(p =>
                p.Required ? $"--{p.Name} <{p.Type.Name}>" : $"[--{p.Name} <{p.Type.Name}>]"));
            text.Append($"  {OperationNames.Cli(operation.Name)} {values}".TrimEnd());
            text.Append(operation.Description is { } description ? $"\n      {description}\n" : "\n");
        }
        output.Write(text.ToString());
    }

    public void Error(Error failed) => error.WriteLine($"{failed.Code}: {failed.Message}");

    public async Task ResultAsync(IMessageResult result) {
        if (result.Error is { } failed) {
            await error.WriteLineAsync($"{failed.Code}: {failed.Message}").ConfigureAwait(false);
        } else if (Text(result.Value) is { } text) {
            await output.WriteLineAsync(text).ConfigureAwait(false);
        }
    }

    static string? Text(object? value) => value switch {
        null or Unit => null,
        string text => text,
        _ when value.GetType().IsPrimitive || value is decimal => Convert.ToString(value, CultureInfo.InvariantCulture),
        _ => JsonSerializer.Serialize(value, value.GetType(), Indented),
    };
}
