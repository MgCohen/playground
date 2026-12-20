using System.Text.Json;
using DocKit.Features.Documents.Slices.GetField;
using DocKit.Features.Documents.Slices.NewDocument;
using DocKit.Features.Render.Domain;
using DocKit.Features.Render.Slices.RenderDocument;
using DocKit.Plugins.Store;

namespace DocKit.Tests;

// The use cases E1 to E6 of the DocKit spec.
public class UseCaseTests : StoreFixture
{
    const string Idea = """
        { "title": "Export of documents", "topics": [ { "subtitle": "Targets", "text": "Notion, slides and Markdown." } ] }
        """;
    const string Parts = """
        { "title": "Targets", "pillars": [ { "name": "Notion", "text": "Pages." }, { "name": "Slides", "text": "Decks." } ] }
        """;

    [Test]
    public void E1_FillAllSlotsFromADumpInOneSave()
    {
        var created = Bus.Send(new NewDocumentRequest("concept-brief", "Export spike", "We export documents to Notion."));
        Assert.That(created.Slots, Is.EqualTo(new[] { "idea", "parts" }));

        var result = Save(created.Id, $$"""{ "slots": { "idea": {{Idea}}, "parts": {{Parts}} } }""");

        Assert.That(result.Ok, Is.True, string.Join("; ", result.Errors.SelectMany(e => e.Value)));
        Assert.That(result.Saved, Is.EquivalentTo(new[] { "idea", "parts" }));
        Assert.That(Render(created.Id), Does.Contain("## Export of documents").And.Contain("| Notion | Slides |"));
        Assert.That(new DocumentFiles(new StoreFolder(Root)).Get(created.Id)["context"]!.GetValue<string>(), Does.Contain("Notion"));
    }

    [Test]
    public void E1_ASlotThatFailsTheCheckIsNotSavedAndTheOthersAre()
    {
        var id = NewBrief("Export spike");
        var oneColumn = """{ "title": "Targets", "pillars": [ { "name": "Notion", "text": "Pages." } ] }""";

        var result = Save(id, $$"""{ "slots": { "idea": {{Idea}}, "parts": {{oneColumn}} } }""");

        Assert.That(result.Saved, Is.EqualTo(new[] { "idea" }));
        Assert.That(result.Errors["parts"], Has.Some.Contains("at least 2 items"));
        Assert.That(new DocumentFiles(new StoreFolder(Root)).Get(id)["slots"]!["parts"], Is.Null);
    }

    [Test]
    public void E1_SchemaCheckRefusesTwoLinesInALineField()
    {
        var result = Save("dockit-brief", """{ "set": { "idea.title": "two\nlines" } }""");
        Assert.That(result.Errors["idea"], Has.Some.Contains("/title"));
    }

    [Test]
    public void E2_AValueChangeInAnotherDocumentShowsAtTheNextRender()
    {
        Assert.That(Render("dockit-brief"), Does.Contain("The lead of DocKit is Ana."));

        Save("dockit", """{ "props": { "Lead": "Bea" } }""");

        Assert.That(Render("dockit-brief"), Does.Contain("The lead of DocKit is Bea."));
    }

    [Test]
    public void E2_ARenameChangesNoLinkAndTheAgentSeesTheNewTitle()
    {
        var before = File.ReadAllText(Path.Combine(Root, "docs", "dockit-brief.json"));

        Save("dockit", """{ "title": "DocKit core" }""");

        Assert.That(Render("dockit-brief"), Does.Contain("The lead of DocKit core is Ana."));
        Assert.That(File.ReadAllText(Path.Combine(Root, "docs", "dockit-brief.json")), Is.EqualTo(before));
        var field = Bus.Send(new GetFieldRequest("dockit-brief#idea.topics[1].text"));
        Assert.That(field.Value!.ToString(), Is.EqualTo("The lead of {{DocKit core.title}} is {{DocKit core.Lead}}."));
    }

    [Test]
    public void E3_EachDocumentGetsTheSameRenderOfABlock()
    {
        var id = NewBrief("Export spike");
        Save(id, $$"""{ "slots": { "idea": {{Idea}} } }""");

        var html = Render(id, "html");

        Assert.That(html, Does.Contain("<section class=\"panel\">").And.Contain("<h2>Export of documents</h2>"));
        Assert.That(Render("dockit-brief", "html"), Does.Contain("<section class=\"panel\">"));
    }

    [Test]
    public void E3_AChildBlockRendersInsideItsParent()
    {
        var html = Render("dockit-brief", "html");
        Assert.That(html, Does.Contain("<aside class=\"callout\"><b>Note</b>"));
    }

    [Test]
    public void E4_APatchChangesOnlyTheGivenField()
    {
        var result = Save("dockit-brief", """{ "set": { "idea.topics[0].text": "Each block has a schema and renders." } }""");

        Assert.That(result.Ok, Is.True);
        var md = Render("dockit-brief");
        Assert.That(md, Does.Contain("Each block has a schema and renders.").And.Contain("The lead of DocKit is Ana."));
    }

    [Test]
    public void E4_APatchCanAddAListItem()
    {
        var result = Save("dockit-brief", """{ "set": { "idea.topics[2]": { "subtitle": "Views", "text": "Filter and sort." } } }""");
        Assert.That(result.Ok, Is.True);
        Assert.That(Render("dockit-brief"), Does.Contain("**Views**"));
    }

    [Test]
    public void E5_TheSheetGivesSlotInstructionFieldGuidesAndContext()
    {
        var id = NewBrief("Export spike");
        var sheet = JsonSerializer.Deserialize<AgentDoc>(Bus.Send(new RenderDocumentRequest(id, "agent")).Content, JsonText.Options)!;

        Assert.That(sheet.Context, Is.EqualTo("dump"));
        Assert.That(sheet.LibraryGuide, Does.Contain("Simplified Technical English"));
        var idea = sheet.Slots.Single(s => s.Slot == "idea");
        Assert.That(idea.Instructions, Does.StartWith("The concept that we model"));
        Assert.That(idea.Filled, Is.False);
        Assert.That(idea.Fields.Select(f => f.Path), Does.Contain("idea.topics[].text"));
        Assert.That(idea.Fields.Single(f => f.Path == "idea.title").Guide, Is.EqualTo("Noun phrase, 8 words maximum."));
    }

    [Test]
    public void E6_HumanOutputHasNoInstructionsAndAgentOutputHasThem()
    {
        var html = Render("dockit-brief", "html");
        var agent = Render("dockit-brief", "agent");

        Assert.That(html, Does.Not.Contain("The concept that we model").And.Not.Contain("Noun phrase"));
        Assert.That(agent, Does.Contain("The concept that we model").And.Contain("Noun phrase"));
        Assert.That(agent, Does.Contain("{{DocKit.Lead}}"));
    }
}
