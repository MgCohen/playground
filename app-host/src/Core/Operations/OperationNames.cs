namespace AppHosting;

using System.Text;

// The one name rule. The canonical name is "group/name" in kebab case. Each transport shows it in its own form.
public static class OperationNames {
    public static string Of(string group, string name) => $"{Kebab(group)}/{Kebab(name)}";

    public static string Kebab(string name) {
        var text = new StringBuilder();
        for (var i = 0; i < name.Length; i++) {
            if (char.IsUpper(name[i]) && i > 0 && name[i - 1] != '-' && name[i - 1] != '/') {
                text.Append('-');
            }
            text.Append(char.ToLowerInvariant(name[i]));
        }
        return text.ToString();
    }

    public static string Cli(string name) => name.Replace('/', ' ');

    // MCP tool names permit letters, digits, '_' and '-'.
    public static string Tool(string name) => name.Replace('/', '_');

    public static string FromTool(IEnumerable<string> names, string tool) =>
        names.FirstOrDefault(name => Tool(name) == tool) ?? tool;

    // Finds a name: the full name, else the short name (after '/') if only one operation has it.
    public static Result<string> Find(IReadOnlyCollection<string> names, string query) {
        if (names.FirstOrDefault(n => string.Equals(n, query, StringComparison.OrdinalIgnoreCase)) is { } full) {
            return full;
        }
        var matches = names.Where(n => string.Equals(ShortOf(n), query, StringComparison.OrdinalIgnoreCase)).ToList();
        return matches.Count switch {
            1 => matches[0],
            0 => Errors.Of(Errors.NotFound, $"The app has no operation '{query}'. The operations are: {List(names)}."),
            _ => Errors.Of(Errors.Ambiguous, $"'{query}' names more than one operation: {List(matches)}. Use the full name."),
        };
    }

    // The words of a command line: "group name" or "name".
    public static Result<string> FromWords(IReadOnlyCollection<string> names, IReadOnlyList<string> words) => words.Count switch {
        0 => Errors.Of(Errors.NotFound, $"Name one operation: {List(names)}."),
        1 => Find(names, words[0]),
        _ => Find(names, $"{words[0]}/{words[1]}"),
    };

    static string ShortOf(string name) => name[(name.LastIndexOf('/') + 1)..];

    static string List(IEnumerable<string> names) => string.Join(", ", names.Order(StringComparer.Ordinal));
}
