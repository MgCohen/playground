namespace Serialization;

using System.Text;

internal static class KebabCase {
    public static string Of(string name) {
        var text = new StringBuilder();
        for (var i = 0; i < name.Length; i++) {
            var c = name[i];
            var nextIsLower = i + 1 < name.Length && char.IsLower(name[i + 1]);
            if (i > 0 && char.IsUpper(c) && (!char.IsUpper(name[i - 1]) || nextIsLower)) {
                text.Append('-');
            }
            text.Append(char.ToLowerInvariant(c));
        }
        return text.ToString();
    }

    public static string ToPascal(string kebab) =>
        string.Concat(kebab.Split('-').Where(part => part.Length > 0)
            .Select(part => char.ToUpperInvariant(part[0]) + part.Substring(1)));
}
