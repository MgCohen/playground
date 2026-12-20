namespace CodePatterns;

public sealed class Composer(IReadOnlyDictionary<string, IPattern> catalog)
{
    public Draft Compose(Spec spec)
    {
        var patterns = spec.Patterns.Select(Find).ToList();
        foreach (var pattern in patterns)
        {
            CheckRequires(pattern, spec.Patterns);
        }
        var duplicate = spec.Patterns.GroupBy(name => name).FirstOrDefault(group => group.Count() > 1);
        if (duplicate is not null)
        {
            throw new InvalidOperationException($"Pattern '{duplicate.Key}' is in the spec more than one time.");
        }

        var draft = new Draft();
        foreach (var pattern in patterns)
        {
            pattern.Apply(spec, draft.For(pattern.Name));
        }
        return draft;
    }

    IPattern Find(string name) =>
        catalog.TryGetValue(name, out var pattern)
            ? pattern
            : throw new InvalidOperationException($"Unknown pattern '{name}'. Known: {string.Join(", ", catalog.Keys)}.");

    static void CheckRequires(IPattern pattern, IReadOnlyList<string> names)
    {
        var missing = pattern.Requires.Where(required => !names.Contains(required)).ToList();
        if (missing.Count > 0)
        {
            throw new InvalidOperationException($"Pattern '{pattern.Name}' requires {string.Join(", ", missing)}. Add it to the spec.");
        }
    }
}
