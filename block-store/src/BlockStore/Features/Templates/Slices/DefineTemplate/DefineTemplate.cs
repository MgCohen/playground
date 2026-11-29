using System.Text.Json.Nodes;
using BlockStore.Features.Documents.Domain;
using BlockStore.Features.Templates.Domain;
using BlockStore.Plugins.Messages;
using BlockStore.Plugins.Storage;

namespace BlockStore.Features.Templates.Slices.DefineTemplate;

public sealed record DefineTemplateCommand(
    string Key,
    string Name,
    string? Collection,
    string TitleFormat,
    IReadOnlyDictionary<string, JsonNode?>? Defaults,
    IReadOnlyList<BlockInput> Content) : ICommand<Template>;

public sealed class DefineTemplateHandler(IRepository<Template> templates, BlockTree tree) : IHandler<DefineTemplateCommand, Template>
{
    public async Task<Result<Template>> HandleAsync(DefineTemplateCommand command, CancellationToken ct)
    {
        var problems = tree.Validate(command.Content);
        if (problems.Count > 0)
        {
            return new Error("invalid", string.Join("; ", problems));
        }

        var existing = (await templates.ListAsync(t => t.Key == command.Key, ct)).FirstOrDefault();
        var template = new Template(
            existing?.Id ?? Ids.New("tpl"),
            command.Key,
            command.Name,
            command.Collection,
            command.TitleFormat,
            command.Defaults ?? new Dictionary<string, JsonNode?>(),
            command.Content,
            0);
        return (await templates.SaveAsync(template, null, (t, v) => t with { Version = v }, ct)).Saved!;
    }
}
