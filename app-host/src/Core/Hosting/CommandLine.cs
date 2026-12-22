namespace AppHosting;

using System.Collections.ObjectModel;

// The one parser of a command line: the words before the first option, then the options.
// "--key=value" and "--key value" give a value; "--flag" alone gives "true". Single-dash arguments are ignored,
// so the raw arguments of a player (for example "-batchmode") do not stop the start.
public sealed record CommandLine(IReadOnlyList<string> Words, IReadOnlyDictionary<string, string?> Options) {
    public static CommandLine Parse(IReadOnlyList<string> args) {
        var words = args.TakeWhile(a => !a.StartsWith('-')).ToList();
        var options = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        for (var i = words.Count; i < args.Count; i++) {
            if (args[i].Length <= 2 || !args[i].StartsWith("--", StringComparison.Ordinal)) {
                continue;
            }
            var name = args[i][2..];
            var equals = name.IndexOf('=');
            if (equals >= 0) {
                options[name[..equals]] = name[(equals + 1)..];
            } else if (i + 1 < args.Count && !args[i + 1].StartsWith('-')) {
                options[name] = args[++i];
            } else {
                options[name] = "true";
            }
        }
        return new CommandLine(words, options);
    }
}
