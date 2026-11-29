using System.Text.Json.Nodes;
using BlockStore.Features.Documents.Domain;
using BlockStore.Features.Documents.Slices.CreateDocument;
using BlockStore.Features.Templates.Domain;
using BlockStore.Plugins.Messages;
using BlockStore.Plugins.Storage;

namespace BlockStore.Features.Templates.Slices.Instantiate;

/// <summary>Makes a new page from a template. <paramref name="Properties"/> replace the defaults of the template.</summary>
public sealed record InstantiateCommand(
    string Template,
    string Title,
    IReadOnlyDictionary<string, string>? Inputs = null,
    IReadOnlyDictionary<string, JsonNode?>? Properties = null) : ICommand<DocumentRef>;

public sealed class InstantiateHandler(IRepository<Template> templates, Placeholders placeholders, ISender sender, TimeProvider clock)
    : IHandler<InstantiateCommand, DocumentRef>
{
    public async Task<Result<DocumentRef>> HandleAsync(InstantiateCommand command, CancellationToken ct)
    {
        var template = (await templates.ListAsync(t => t.Key == command.Template || t.Id == command.Template, ct)).FirstOrDefault();
        if (template is null)
        {
            return new Error("not_found", $"no template '{command.Template}'");
        }

        var context = new TemplateContext(command.Title, command.Inputs ?? new Dictionary<string, string>(), clock.GetUtcNow());
        var properties = template.Defaults.ToDictionary(kv => kv.Key, kv => placeholders.Apply(kv.Value, context));
        foreach (var (name, value) in command.Properties ?? new Dictionary<string, JsonNode?>())
        {
            properties[name] = value;
        }

        // The sender, not a direct call: the create slice keeps all rules of a new page in one place.
        return await sender.SendAsync(
            new CreateDocumentCommand(
                placeholders.Apply(template.TitleFormat, context),
                template.Collection,
                properties,
                template.Content.Select(b => Copy(b, context)).ToList()),
            ct);
    }

    private BlockInput Copy(BlockInput input, TemplateContext context) =>
        new(input.Type, (JsonObject)placeholders.Apply(input.Data, context)!, input.Content?.Select(c => Copy(c, context)).ToList());
}
