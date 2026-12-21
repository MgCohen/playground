namespace Serialization;

using Messages.Contracts;
using TypeScan;

static class SerializerErrors {
    public static Error NotFound(Type baseType, string? key, IEnumerable<string> keys) => new(
        CodeOf(baseType, "not_found"),
        $"No {TypeKeys.BaseNameOf(baseType)} has the key '{key}'. "
        + $"The keys are: {string.Join(", ", keys.OrderBy(k => k, StringComparer.Ordinal))}.");

    public static Error Ambiguous(Type baseType, string key, IEnumerable<Type> types) => new(
        CodeOf(baseType, "ambiguous"),
        $"Two {TypeKeys.BaseNameOf(baseType)} types have the key '{key}': "
        + $"{string.Join(", ", types.Select(t => t.FullName))}.");

    public static Error NotValid(string message) => new("value.not_valid", message);

    static string CodeOf(Type baseType, string kind) => $"{KebabCase.Of(TypeKeys.BaseNameOf(baseType))}.{kind}";
}
