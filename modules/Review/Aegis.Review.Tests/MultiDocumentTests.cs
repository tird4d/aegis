using Aegis.Contracts.Models;
using Aegis.Review.Handlers;
using Aegis.Review.Models;
using Aegis.Review.Rules;

namespace Aegis.Review.Tests;

// The claim of the design draft (spec 10): two invoices, a photo of the first one, and a broken PDF.
public class MultiDocumentTests
{
    private readonly FakeWorld world = new();
    private readonly AgentRun run;

    public MultiDocumentTests()
    {
        run = world.AddRun(Recommendation.ReferToExpert, DateTimeOffset.UtcNow);
        run = world.AddTool(run, "CheckRiskSignals", ["PossibleDuplicateInvoice"],
            new { PossibleDuplicateInvoice = new { files = new[] { "f1", "f3" } } });
        run = world.AddTool(run, "CalculatePayout", [], new { deductible = 500, sumInsured = 50000, payout = 4415 });
        run = world.AddTool(run, "ListMissingDocuments", ["MissingPoliceReport", "BetterCopyNeeded"], new { });

        AddFile("f1", "rechnung.pdf", ReadOutcome.Ok);
        AddFile("f2", "trocknung.pdf", ReadOutcome.Ok);
        AddFile("f3", "IMG_2041.jpg", ReadOutcome.Ok);
        AddFile("f4", "scan_003.pdf", ReadOutcome.Unreadable);
    }

    private void AddFile(string id, string name, ReadOutcome outcome)
    {
        world.Files.Add(new ClaimFile(id, name, "application/pdf", 1, id, $"claims/x/{id}"));
        world.Read.Add(new DocumentRecord(id, run.ClaimId, name, "", null, 1, outcome, null, DateTimeOffset.UtcNow));
    }

    private Task<ClaimReview?> LoadAsync() =>
        new ReviewQueries(world, world, world, world, world, world, world).GetClaimAsync(run.ClaimId);

    private static ReviewDocument Invoice(string id, string vendor, DateOnly date, decimal total) =>
        new(id, $"{id}.pdf", "application/pdf", ReadOutcome.Ok, null, new FileExtraction(id, Guid.Empty, $"{id}.pdf", DocumentType.Invoice,
            new InvoiceFacts(new(vendor, vendor), new(date, ""), new(total, ""), null), null, null, [], null, null, 0, 0, default), []);

    [Fact]
    public async Task Every_file_is_listed_also_the_broken_one()
    {
        var review = (await LoadAsync())!;

        Assert.Equal(["f1", "f2", "f3", "f4"], review.Documents.Select(d => d.FileId));
        Assert.True(review.Documents[3].NeedsNewCopy);
    }

    [Fact]
    public async Task A_warning_is_shown_at_the_files_it_is_about()
    {
        var documents = (await LoadAsync())!.Documents;

        Assert.Equal(["PossibleDuplicateInvoice"], documents[0].Warnings);
        Assert.Empty(documents[1].Warnings);
        Assert.Equal(["PossibleDuplicateInvoice"], documents[2].Warnings);
    }

    [Fact]
    public async Task The_approval_letter_names_only_the_counted_invoices()
    {
        var review = (await LoadAsync())!;
        var counted = new[] { Invoice("f1", "Sanitär Muster GmbH", new(2026, 12, 18), 1284.50m), Invoice("f2", "Trocknungsdienst Beispiel", new(2026, 12, 22), 2346m) };

        var letter = LetterTemplates.Build(HumanDecision.Approve, review, 3130.50m, counted);

        Assert.Contains("- Sanitär Muster GmbH vom 18.12.2026: 1.284,50 €\n- Trocknungsdienst Beispiel vom 22.12.2026: 2.346,00 €", letter);
        Assert.Contains("Wir überweisen Ihnen 3.130,50 €. Die Selbstbeteiligung von 500,00 € ist bereits abgezogen.", letter);
        Assert.Contains(LetterRenderer.CustomerToken, letter);
    }

    [Fact]
    public async Task A_changed_amount_makes_no_claim_about_the_deductible()
    {
        var letter = LetterTemplates.Build(HumanDecision.Approve, (await LoadAsync())!, 1000m, [Invoice("f1", "A", new(2026, 12, 18), 1284.50m)]);

        Assert.Contains("1.000,00 €", letter);
        Assert.DoesNotContain("Selbstbeteiligung", letter);
    }

    [Fact]
    public async Task The_request_letter_lists_missing_documents_and_broken_files()
    {
        var letter = LetterTemplates.Build(HumanDecision.RequestDocuments, (await LoadAsync())!, null, []);

        Assert.Contains("- den Polizeibericht\n- eine besser lesbare Kopie der Datei scan_003.pdf", letter);
    }

    // The numbers of the design draft: 3 invoices → 4.415,00 €; without the photo → 3.130,50 €.
    [Fact]
    public async Task Leaving_out_an_invoice_changes_the_payout()
    {
        var review = (await LoadAsync())! with
        {
            Documents = [Invoice("f1", "A", new(2026, 12, 18), 1284.50m), Invoice("f2", "B", new(2026, 12, 22), 2346m), Invoice("f3", "A", new(2026, 12, 18), 1284.50m)],
        };
        var workspace = new ReviewWorkspace(review);
        Assert.Equal(4415m, workspace.Payout);

        workspace.SetCounted("f3", false);

        Assert.Equal(3130.50m, workspace.Payout);
        Assert.Equal(["f1", "f2"], workspace.CountedInvoices.Select(i => i.FileId));
    }

    [Fact]
    public async Task Moving_goes_around_the_list_of_files()
    {
        var workspace = new ReviewWorkspace((await LoadAsync())!);
        workspace.Move(-1);
        Assert.Equal("f4", workspace.Selected!.FileId);
        workspace.Move(1);
        Assert.Equal("f1", workspace.Selected!.FileId);
    }

    [Fact]
    public async Task Checks_name_their_files_and_say_which_tool_did_not_run()
    {
        var checks = CheckList.Build((await LoadAsync())!);

        Assert.Equal(["f1", "f3"], checks.Single(c => c.Title == "Rechnung vermutlich doppelt").Files);
        Assert.Equal(["f4"], checks.Single(c => c.Title == "Nicht alle Dateien sind gut lesbar").Files);
        Assert.Contains("kein Ergebnis", checks.Single(c => c.Title == "Deckung").Text);
    }

    // Found with the first real claim: the model did not call CalculatePayout, and the panel had no amount.
    [Fact]
    public void A_tool_the_model_skipped_still_has_a_result()
    {
        var payout = new ToolResult("CalculatePayout", "Calculated", [], new Dictionary<string, object?> { ["deductible"] = 500m, ["sumInsured"] = 50000m, ["payout"] = 4415m });

        Assert.Equal(4415m, ToolResults.Payout(run with { ToolCalls = [], AllResults = [payout] })!.Payout);
    }

    [Fact]
    public async Task A_letter_without_an_amount_shows_an_open_placeholder()
    {
        var letter = LetterTemplates.Build(HumanDecision.Approve, (await LoadAsync())!, null, []);

        Assert.Equal(["[CUSTOMER]", "[BETRAG]"], LetterRenderer.UnresolvedTokens(letter));
    }

    [Fact]
    public async Task The_rejection_letter_promises_no_money()
    {
        var letter = LetterTemplates.Build(HumanDecision.Reject, (await LoadAsync())!, 3130.50m, []);

        Assert.Contains("nicht übernehmen", letter);
        Assert.DoesNotContain("€", letter);
    }
}
