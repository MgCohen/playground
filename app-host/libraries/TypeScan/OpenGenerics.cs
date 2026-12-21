namespace TypeScan;

using System.Globalization;
using TypeScan;

public static class OpenGenerics {
    public static Type? Unify(Type openImplementation, Type service) =>
        service.ContainsGenericParameters
            ? null
            : Implemented(openImplementation)
                .Select(candidate => Solve(openImplementation, candidate, service))
                .FirstOrDefault(closed => closed is not null);

    public static Type? Solve(Type openImplementation, Type pattern, Type actual) =>
        Arguments(openImplementation, pattern, actual) is { } arguments ? Close(openImplementation, arguments) : null;

    public static IEnumerable<Type> ForArgument(Type openImplementation, Type pattern, Type argument) =>
        ArgumentShapesOf(pattern, argument)
            .Select(shape => Solve(openImplementation, pattern, shape))
            .OfType<Type>();

    public static IReadOnlyList<Type> ArgumentShapesOf(Type pattern, Type argument) {
        if (pattern.IsGenericParameter) {
            return [argument];
        }
        if (!pattern.IsGenericType) {
            return [];
        }
        var definition = pattern.GetGenericTypeDefinition();
        return ClosedBase.OfSelfOrBase(argument, definition) is { } closed
            ? [closed]
            : [.. argument.GetInterfaces().Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == definition)];
    }

    public static Type[]? Arguments(Type openImplementation, Type pattern, Type actual) {
        var parameters = openImplementation.GetGenericArguments();
        var map = new Dictionary<Type, Type>();
        if (!Match(pattern, actual, map) || parameters.Any(p => !map.ContainsKey(p))) {
            return null;
        }
        return [.. parameters.Select(p => map[p])];
    }

    public static string? Unmet(Type definition, IReadOnlyList<Type> arguments) =>
        ConstraintTypeArguments.Unmet(definition.GetGenericArguments(), arguments);

    public static bool UsesEachParameter(Type definition, Type pattern) {
        var used = new HashSet<Type>();
        AddParameters(pattern, used);
        return definition.GetGenericArguments().All(used.Contains);
    }

    public static Type? Close(Type definition, IReadOnlyList<Type> arguments) {
        var parameters = definition.GetGenericArguments();
        if (parameters.Length != arguments.Count || !ConstraintTypeArguments.Meet(parameters, arguments)) {
            return null;
        }
        try {
            return definition.MakeGenericType([.. arguments]);
        } catch (ArgumentException) {
            return null;
        }
    }

    public static IEnumerable<Type> Implemented(Type type) {
        for (var current = type; current is not null && current != typeof(object); current = current.BaseType) {
            yield return current;
        }
        foreach (var contract in type.GetInterfaces()) {
            yield return contract;
        }
    }

    public static string NameOf(Type definition) {
        if (!definition.IsGenericType) {
            return definition.FullName ?? definition.Name;
        }
        var arguments = definition.GetGenericArguments();
        var names = new List<string>();
        var used = 0;
        foreach (var type in OuterFirst(definition)) {
            var tick = type.Name.IndexOf('`');
            var own = tick < 0 ? 0 : ArityOf(type.Name.Substring(tick + 1));
            var bare = tick < 0 ? type.Name : type.Name.Substring(0, tick);
            var parameters = arguments.Skip(used).Take(own).Select(a => a.Name);
            names.Add(own == 0 ? bare : $"{bare}<{string.Join(", ", parameters)}>");
            used += own;
        }
        var space = string.IsNullOrEmpty(definition.Namespace) ? "" : definition.Namespace + ".";
        return space + string.Join(".", names);
    }

    internal static IEnumerable<Type> CloseOver(Type definition, IReadOnlyList<Type> candidates) {
        IEnumerable<Type[]> choices = [[]];
        foreach (var parameter in definition.GetGenericArguments()) {
            var fits = ConstraintTypeArguments.For(parameter, candidates).ToList();
            choices = [.. choices.SelectMany(chosen => fits.Select(fit => (Type[])[.. chosen, fit]))];
        }
        return choices.Select(arguments => Close(definition, arguments)).OfType<Type>();
    }

    static int ArityOf(string text) => int.Parse(text, NumberStyles.None, CultureInfo.InvariantCulture);

    static IEnumerable<Type> OuterFirst(Type type) {
        var chain = new List<Type>();
        for (var current = type; current is not null; current = current.DeclaringType) {
            chain.Insert(0, current);
        }
        return chain;
    }

    static void AddParameters(Type type, HashSet<Type> used) {
        if (type.IsGenericParameter) {
            used.Add(type);
        } else if (type.IsGenericType) {
            foreach (var argument in type.GetGenericArguments()) {
                AddParameters(argument, used);
            }
        } else if (type.HasElementType) {
            AddParameters(type.GetElementType()!, used);
        }
    }

    static bool Match(Type pattern, Type actual, Dictionary<Type, Type> map) {
        if (pattern.IsGenericParameter) {
            if (map.TryGetValue(pattern, out var bound)) {
                return bound == actual;
            }
            map[pattern] = actual;
            return true;
        }
        if (!pattern.ContainsGenericParameters) {
            return pattern == actual;
        }
        if (!pattern.IsGenericType || !actual.IsConstructedGenericType
            || pattern.GetGenericTypeDefinition() != actual.GetGenericTypeDefinition()) {
            return false;
        }
        var patternArguments = pattern.GetGenericArguments();
        var actualArguments = actual.GetGenericArguments();
        for (var i = 0; i < patternArguments.Length; i++) {
            if (!Match(patternArguments[i], actualArguments[i], map)) {
                return false;
            }
        }
        return true;
    }
}
