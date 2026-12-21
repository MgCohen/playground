namespace Messages.Handlers;

sealed record ScopedType(Type Type, int Priority, Type Message);

sealed record ScopeLists(
    IReadOnlyList<ScopedType> Validators, IReadOnlyList<ScopedType> BeforeHooks, IReadOnlyList<ScopedType> AfterHooks) {
    internal static ScopeLists None { get; } = new([], [], []);

    internal ScopeLists And(ScopeLists other) =>
        new(Union(Validators, other.Validators), Union(BeforeHooks, other.BeforeHooks), Union(AfterHooks, other.AfterHooks));

    internal ScopeLists Then(ScopeLists other) =>
        new(Append(Validators, other.Validators), Append(BeforeHooks, other.BeforeHooks), Append(AfterHooks, other.AfterHooks));

    static List<ScopedType> Append(IReadOnlyList<ScopedType> first, IReadOnlyList<ScopedType> second) =>
        [.. first.Concat(second.Where(s => !first.Any(f => f.Type == s.Type))).OrderByDescending(s => s.Priority)];

    static List<ScopedType> Union(IReadOnlyList<ScopedType> first, IReadOnlyList<ScopedType> second) {
        List<ScopedType> all = [.. first.Concat(second.Where(s => !first.Any(f => f.Type == s.Type)))];
        return [.. all
            .OrderByDescending(s => s.Priority)
            .ThenByDescending(s => MessageTypes.Nearness(s.Message, all.Select(other => other.Message)))];
    }
}
