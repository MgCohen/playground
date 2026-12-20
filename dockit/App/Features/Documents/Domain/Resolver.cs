namespace DocKit.Features.Documents.Domain;

using System.Globalization;

public sealed class Resolver(DocReader reader) {
    public const int MaxDepth = 4;

    public string Show(RichText? text) => Show(text, []);

    public string Show(PropValue? value) => Show(value, []);

    string Show(PropValue? value, List<string> path) =>
        value?.Number is { } number ? number.ToString(CultureInfo.InvariantCulture) : Show(value?.Text, path);

    string Show(RichText? text, List<string> path) =>
        text is null ? "" : string.Concat(text.Parts.Select(p => p.IsRef ? Ref(p.Ref!, p.Prop!, path) : p.Literal));

    string Ref(string id, string prop, List<string> path) {
        if (path.Contains(id)) {
            return "[cycle]";
        }
        if (path.Count >= MaxDepth) {
            return "[too deep]";
        }
        return reader.Title(id) is null ? "[missing document]" : Show(reader.Prop(id, prop), [.. path, id]);
    }
}
