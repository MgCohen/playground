namespace CodePatterns;

public interface IPattern
{
    string Name { get; }

    IReadOnlyList<string> Requires { get; }

    void Apply(Spec spec, Slots slots);
}
