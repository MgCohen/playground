namespace DocKit.Features.Documents.Domain;

public sealed record FieldPlace(string Path, string GuideKey) {
    public FieldPlace Child(string name) => new($"{Path}.{name}", GuideKey == "" ? name : $"{GuideKey}.{name}");

    public FieldPlace Item(int? index) => this with { Path = $"{Path}[{index}]" };
}
