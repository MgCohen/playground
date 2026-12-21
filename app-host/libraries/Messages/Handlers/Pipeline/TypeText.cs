namespace Messages.Handlers;

static class TypeText {
    internal static string Of(Type type) {
        if (!type.IsGenericType) {
            return type.Name;
        }
        var tick = type.Name.IndexOf('`');
        var bare = tick < 0 ? type.Name : type.Name.Substring(0, tick);
        var arguments = type.GetGenericArguments();
        return type.IsGenericTypeDefinition
            ? $"{bare}<{new string(',', arguments.Length - 1)}>"
            : $"{bare}<{string.Join(", ", arguments.Select(Of))}>";
    }
}
