namespace Serialization;

using System.Reflection;
using TypeScan;

public static class TypeKeys {
    const string GroupMember = "Group";
    const string NameMember = "Name";
    const BindingFlags Statics = BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy;

    public static IReadOnlyList<string> Of(Type type, Type baseType, TypesOf types) {
        var name = NameOf(type, baseType);
        return [$"{GroupOf(type, types)}/{name}", name];
    }

    public static string NameOf(Type type, Type baseType) {
        if (StaticText(type, NameMember) is { } name) {
            return name;
        }
        var suffix = BaseNameOf(baseType);
        return KebabCase.Of(type.Name.Length > suffix.Length && type.Name.EndsWith(suffix, StringComparison.Ordinal)
            ? type.Name.Substring(0, type.Name.Length - suffix.Length)
            : type.Name);
    }

    // The group is the static Group of the type, or else the last part of the nearest scope namespace (a module root),
    // or else the last part of the namespace of the type.
    public static string GroupOf(Type type, TypesOf types) {
        if (StaticText(type, GroupMember) is { } group) {
            return group;
        }
        var space = type.Namespace ?? "";
        var root = types.Scope.Namespaces
            .Where(name => space == name || space.StartsWith(name + ".", StringComparison.Ordinal))
            .OrderByDescending(name => name.Length)
            .FirstOrDefault();
        return KebabCase.Of(LastPart(root ?? space, type.Name));
    }

    static string LastPart(string name, string fallback) =>
        name.Length == 0 ? fallback : name.Substring(name.LastIndexOf('.') + 1);

    public static string BaseNameOf(Type baseType) {
        var name = baseType.Name;
        var tick = name.IndexOf('`');
        name = tick < 0 ? name : name.Substring(0, tick);
        return name.Length > 1 && name[0] == 'I' && char.IsUpper(name[1]) ? name.Substring(1) : name;
    }

    static string? StaticText(Type type, string member) =>
        type.GetProperty(member, Statics) is { } property && property.GetValue(null) is string text ? text : null;
}
