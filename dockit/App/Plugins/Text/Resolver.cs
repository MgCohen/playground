using System.Globalization;
using DocKit.Plugins.Store;

namespace DocKit.Plugins.Text;

// Reads the current value of each reference at render time. Nothing is copied into the document.
public sealed class Resolver(IDocs docs)
{
    public const int MaxDepth = 4;

    public string Show(RichText? text) => Show(text, []);

    public string Show(PropValue? value) => Show(value, []);

    string Show(PropValue? value, List<string> path) =>
        value?.Number is { } n ? n.ToString(CultureInfo.InvariantCulture) : Show(value?.Text, path);

    string Show(RichText? text, List<string> path) =>
        text is null ? "" : string.Concat(text.Parts.Select(p => p.IsRef ? Ref(p.Ref!, p.Prop!, path) : p.Literal));

    string Ref(string id, string prop, List<string> path)
    {
        if (path.Contains(id)) return "[cycle]";
        if (path.Count >= MaxDepth) return "[too deep]";
        if (docs.Title(id) is null) return "[missing document]";
        return Show(docs.Prop(id, prop), [.. path, id]);
    }
}
