using System.CommandLine;
using System.Text.Json;
using System.Text.Json.Nodes;
using DocKit.Plugins.Store;
using Microsoft.Extensions.DependencyInjection;

namespace DocKit.Host;

// What each slice command needs: the --store option, and one way to send a request and print the response.
public sealed class Cli
{
    public Option<string> Store { get; } = new("--store")
    {
        Description = "The store folder. Default: $DOCKIT_STORE, else ./store",
        DefaultValueFactory = _ => Environment.GetEnvironmentVariable("DOCKIT_STORE") ?? "store",
        Recursive = true,
    };

    // Prints the response as JSON, or as the text that show gives. Exit code 1 on an error.
    public int Send<T>(ParseResult p, Func<IRequest<T>> request, Func<T, string>? show = null, Func<T, int>? code = null)
    {
        try
        {
            using var services = Services.ForStore(p.GetValue(Store)!);
            var response = services.GetRequiredService<Bus>().Send(request());
            Console.WriteLine(show is null ? JsonText.Write(response!) : show(response));
            return code?.Invoke(response) ?? 0;
        }
        catch (DocKitException e)
        {
            Console.Error.WriteLine("error: " + e.Message);
            return 1;
        }
    }

    // A file, "-" for stdin, or the text itself.
    public static string ReadText(string value) =>
        value == "-" ? Console.In.ReadToEnd() : File.Exists(value) ? File.ReadAllText(value) : value;

    // JSON if the text is JSON, else the text as a string.
    public static JsonNode Value(string text)
    {
        try { return JsonNode.Parse(text) ?? JsonValue.Create(text); }
        catch (JsonException) { return JsonValue.Create(text); }
    }
}
