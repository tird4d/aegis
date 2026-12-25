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
        new ReviewQueries(world, world, world, world, world, world).GetClaimAsync(run.ClaimId);

    private static ReviewDocument Invoice(string id, string vendor, DateOnly date, decimal total) =>
        new(id, $"{id}.pdf", ReadOutcome.Ok, new FileExtraction(id, Guid.Empty, $"{id}.pdf", DocumentType.Invoice,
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

    [Fact]
    public async Task The_rejection_letter_promises_no_money()
    {
        var letter = LetterTemplates.Build(HumanDecision.Reject, (await LoadAsync())!, 3130.50m, []);

        Assert.Contains("nicht übernehmen", letter);
        Assert.DoesNotContain("€", letter);
    }
}
