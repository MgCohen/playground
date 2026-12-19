using DocKit.Features.Documents.Slices.GetField;
using DocKit.Features.Relations.Slices.Backlinks;
using DocKit.Features.Relations.Slices.View;
using DocKit.Host;

namespace DocKit.Tests;

// Links, values inside text, the typed index, stored rollups and views.
public class RelationTests : StoreFixture
{
    [Test]
    public void BacklinksListLinksAndValuesInsideText()
    {
        var links = Bus.Send(new BacklinksRequest("dockit")).Backlinks;
        Assert.That(links.Select(l => (l.Doc, l.Kind)).Distinct(), Is.EquivalentTo(new[] { ("dockit-brief", "link"), ("dockit-brief", "ref") }));
    }

    [Test]
    public void ARollupIsStoredAndUpdatedWhenALinkedDocumentSaves()
    {
        Assert.That(Row("DocKit"), Is.EqualTo(new[] { "DocKit", "Ana", "Active", "1", "5" }));

        NewBrief("Second brief", effort: 3);
        Assert.That(Row("DocKit"), Is.EqualTo(new[] { "DocKit", "Ana", "Active", "2", "8" }));

        Save("Second brief", """{ "props": { "Effort": 10 } }""");
        Assert.That(Row("DocKit")[4], Is.EqualTo("15"));
    }

    [Test]
    public void AViewFiltersAndSortsOnTypedColumnsWithALookup()
    {
        NewBrief("Small", effort: 1);
        NewBrief("Large", effort: 8);

        var view = Bus.Send(new ViewRequest("concept-brief", ["Effort>1"], "Effort", Desc: true));

        Assert.That(view.Rows.Select(r => r[0]), Is.EqualTo(new[] { "Large", "DocKit brief" }));
        Assert.That(view.Rows[0][1], Is.EqualTo("DocKit"));
    }

    [Test]
    public void ATextReferenceCanShowARollup()
    {
        Save("dockit-brief", """{ "set": { "idea.topics[0].text": "{{DocKit.Briefs}} briefs use this project." } }""");
        Assert.That(Render("dockit-brief"), Does.Contain("1 briefs use this project."));
    }

    [Test]
    public void TwoDocumentsWithOneTitleNeedTheId()
    {
        NewBrief("Twin");
        NewBrief("Twin");

        var result = Save("dockit-brief", """{ "set": { "idea.topics[0].text": "See {{Twin.Status}}." } }""");
        Assert.That(result.Errors["idea"].Single(), Does.Contain("ambiguous"));

        result = Save("dockit-brief", """{ "set": { "idea.topics[0].text": "Effort {{twin-2.Effort}}." } }""");
        Assert.That(result.Ok, Is.True);
    }

    [Test]
    public void AReferenceCycleStopsWithAMarker()
    {
        Save("dockit", """{ "props": { "Status": "see {{DocKit brief.Status}}" } }""");
        Save("dockit-brief", """{ "props": { "Status": "see {{DocKit.Status}}" } }""");

        var field = Bus.Send(new GetFieldRequest("dockit-brief#props.Status"));
        Assert.That(field.Shows, Does.Contain("[cycle]"));
    }

    [Test]
    public void AMissingDocumentShowsAMarker()
    {
        Save("dockit-brief", """{ "set": { "idea.topics[0].text": "Lead {{DocKit.Lead}}." } }""");
        File.Delete(Path.Combine(Root, "docs", "dockit.json"));
        Restart();

        Assert.That(Render("dockit-brief"), Does.Contain("Lead [missing document]."));
    }

    [Test]
    public void AnEditOutsideDocKitIsInTheIndexAtTheNextStart()
    {
        var path = Path.Combine(Root, "docs", "dockit-brief.json");
        File.WriteAllText(path, File.ReadAllText(path).Replace("\"b_effort\": 5", "\"b_effort\": 7"));
        File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddMinutes(1));
        Restart();

        Assert.That(Row("DocKit")[4], Is.EqualTo("7"));
    }

    [Test]
    public void AFileMoveToAnotherFolderKeepsTheDocument()
    {
        Directory.CreateDirectory(Path.Combine(Root, "docs", "archive"));
        File.Move(Path.Combine(Root, "docs", "dockit.json"), Path.Combine(Root, "docs", "archive", "dockit.json"));
        Restart();

        Assert.That(Render("dockit-brief"), Does.Contain("The lead of DocKit is Ana."));
        Assert.That(Row("DocKit")[3], Is.EqualTo("1"));
    }

    [Test]
    public void ARollupCannotBeSet()
    {
        var result = Save("dockit", """{ "props": { "Briefs": 4 } }""");
        Assert.That(result.Errors["props.Briefs"].Single(), Does.Contain("rollup"));
    }

    [Test]
    public void AnUnknownDocumentIsAnError() =>
        Assert.Throws<DocKitException>(() => Bus.Send(new GetFieldRequest("nothing#idea")));

    string?[] Row(string title) => Bus.Send(new ViewRequest("project", [$"title={title}"])).Rows.Single();
}
