namespace CodePatterns;

public static class Order
{
    public const int First = -100;
    public const int Normal = 0;
    public const int Last = 100;
}

public sealed record Line(string Pattern, string Part, string Slot, string Text, int Order);

public sealed class Draft
{
    readonly List<Line> lines = [];

    public IReadOnlyList<Line> Lines => lines;

    public IEnumerable<string> Slot(string part, string slot) =>
        lines.Where(line => line.Part == part && line.Slot == slot).OrderBy(line => line.Order).ThenBy(line => line.Pattern, StringComparer.Ordinal).Select(line => line.Text);

    public Slots For(string pattern) => new(this, pattern);

    internal void Add(Line line) => lines.Add(line);
}

public sealed record Slots(Draft Draft, string Pattern)
{
    public void Add(string part, string slot, string text, int order = Order.Normal) =>
        Draft.Add(new Line(Pattern, part, slot, text, order));
}
