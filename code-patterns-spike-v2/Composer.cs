namespace OperationPatterns;

public sealed class Composer(IReadOnlyDictionary<string, Pattern> catalog)
{
    public Model Compose(Spec spec)
    {
        var duplicate = spec.Patterns.GroupBy(name => name).FirstOrDefault(group => group.Count() > 1);
        if (duplicate is not null)
        {
            throw new InvalidOperationException($"Pattern '{duplicate.Key}' is in the spec more than one time.");
        }
        var patterns = spec.Patterns.Select(Find).ToList();
        foreach (var pattern in patterns)
        {
            if (pattern.Needs is null || pattern.Gives is null)
            {
                throw new InvalidOperationException($"Pattern '{pattern.Name}' returns null for Needs or Gives. Return an empty list.");
            }
        }
        CheckPorts(patterns);

        var model = new Model(spec);
        foreach (var pattern in patterns)
        {
            Run(pattern, "Contract", () => pattern.Contract(spec, new Contract(model, pattern)));
        }
        model.InContract = false;
        foreach (var pattern in patterns)
        {
            Run(pattern, "Apply", () => pattern.Apply(spec, new Operation(model, pattern)));
        }
        foreach (var pattern in patterns)
        {
            model.CheckDeclared(pattern);
        }
        return model;
    }

    static void Run(Pattern pattern, string phase, Action action)
    {
        try
        {
            action();
        }
        catch (InvalidOperationException error) when (error.Message.Contains($"'{pattern.Name}'"))
        {
            throw;
        }
        catch (Exception error)
        {
            throw new InvalidOperationException($"Pattern '{pattern.Name}' failed in {phase}: {error.GetType().Name}: {error.Message}");
        }
    }

    Pattern Find(string name) =>
        catalog.TryGetValue(name, out var pattern)
            ? pattern
            : throw new InvalidOperationException($"Unknown pattern '{name}'. Known: {string.Join(", ", catalog.Keys)}.");

    void CheckPorts(IReadOnlyList<Pattern> patterns)
    {
        foreach (var port in patterns.SelectMany(pattern => pattern.Gives).Distinct())
        {
            var givers = patterns.Where(pattern => pattern.Gives.Contains(port)).Select(pattern => pattern.Name).ToList();
            if (givers.Count > 1)
            {
                throw new InvalidOperationException($"Only one pattern can give port '{port}'. These patterns give it: {string.Join(", ", givers)}.");
            }
        }
        foreach (var pattern in patterns)
        {
            foreach (var port in pattern.Needs.Where(port => !patterns.Any(giver => giver.Gives.Contains(port))))
            {
                var known = catalog.Values.Where(giver => giver.Gives.Contains(port)).Select(giver => giver.Name).ToList();
                var hint = known.Count == 0 ? "No pattern of the catalog gives it." : $"Patterns that give it: {string.Join(", ", known)}.";
                throw new InvalidOperationException($"Pattern '{pattern.Name}' needs port '{port}', but no pattern in the spec gives it. {hint}");
            }
        }
    }
}
