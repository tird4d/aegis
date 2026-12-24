using System.Text;
using Aegis.Contracts.Models;
using Aegis.Intake.Handlers;
using Aegis.Intake.Models;

namespace Aegis.Intake.Tests;

public class SubmitClaimHandlerTests
{
    private readonly FakeFileStore files = new();
    private readonly FakeClaimStore claims = new();
    private readonly SubmitClaimHandler handler;

    public SubmitClaimHandlerTests()
    {
        // xUnit creates a new instance for every test, so every test starts with empty fakes.
        handler = new SubmitClaimHandler(files, claims);
    }

    [Fact]
    public async Task Valid_claim_is_accepted_and_stored()
    {
        var result = await handler.HandleAsync(Request("key-1", Upload("rechnung.pdf", "%PDF-1.7 invoice 1200 EUR")));

        Assert.True(result.IsAccepted);
        var (claim, step) = claims.Saved[result.ClaimId!.Value];
        Assert.Single(claim.Files);
        Assert.Equal(StepStatus.Completed, step.Status);
        Assert.Equal(claim.CorrelationId, step.CorrelationId); // the Dispatcher passes it on
        Assert.Single(files.SavedPaths);
    }

    [Fact]
    public async Task Same_key_twice_creates_one_claim()
    {
        var first = await handler.HandleAsync(Request("key-1", Upload("rechnung.pdf", "%PDF-1.7 invoice 1200 EUR")));
        var second = await handler.HandleAsync(Request("key-1", Upload("rechnung.pdf", "%PDF-1.7 invoice 1200 EUR")));

        Assert.Equal(first.ClaimId, second.ClaimId);
        Assert.Single(claims.Saved);
        Assert.Single(files.SavedPaths);
    }

    [Fact]
    public async Task Parallel_request_that_loses_gets_the_stored_correlation_id()
    {
        var first = await handler.HandleAsync(Request("key-1", Upload("rechnung.pdf", "%PDF-1.7 invoice 1200 EUR")));

        // The second request passes step 4 (it sees no claim yet), then loses at the commit point.
        claims.MissNextGet = true;
        var second = await handler.HandleAsync(Request("key-1", Upload("rechnung.pdf", "%PDF-1.7 invoice 1200 EUR")));

        Assert.Equal(first.ClaimId, second.ClaimId);
        Assert.Equal(first.CorrelationId, second.CorrelationId); // not a new, never-saved one
        Assert.Single(claims.Saved);
    }

    [Fact]
    public async Task Missing_idempotency_key_is_rejected()
    {
        var result = await handler.HandleAsync(Request(null, Upload("rechnung.pdf", "%PDF-1.7 invoice")));

        Assert.False(result.IsAccepted);
        Assert.Contains("Idempotency-Key", result.Errors[0]);
        Assert.Empty(claims.Saved);
    }

    [Fact]
    public async Task Exe_renamed_to_pdf_is_rejected_and_nothing_is_stored()
    {
        var result = await handler.HandleAsync(Request("key-1", Upload("invoice.pdf", "MZ this is a program")));

        Assert.False(result.IsAccepted);
        Assert.Empty(files.SavedPaths);
        Assert.Empty(claims.Saved);
    }

    [Fact]
    public async Task Same_file_twice_in_one_claim_is_stored_once()
    {
        var result = await handler.HandleAsync(Request("key-1",
            Upload("rechnung.pdf", "%PDF-1.7 invoice 1200 EUR"),
            Upload("rechnung-copy.pdf", "%PDF-1.7 invoice 1200 EUR")));

        var (claim, _) = claims.Saved[result.ClaimId!.Value];
        Assert.Single(claim.Files);
    }

    [Fact]
    public async Task Blob_name_has_extension_and_content_type_comes_from_checked_file_type()
    {
        // "RECHNUNG.PDF": upper-case extension; the client sends no trusted content type at all.
        var result = await handler.HandleAsync(Request("key-1", Upload("RECHNUNG.PDF", "%PDF-1.7 invoice")));

        var (claim, _) = claims.Saved[result.ClaimId!.Value];
        var file = claim.Files[0];
        Assert.Equal("application/pdf", file.ContentType);
        Assert.Equal($"claims/{claim.ClaimId}/{file.FileId}.pdf", file.BlobPath);
        Assert.Equal("RECHNUNG.PDF", file.FileName); // the original name is kept in Cosmos
    }

    // ---------- helpers ----------

    private static UploadedFile Upload(string fileName, string content)
    {
        var bytes = Encoding.UTF8.GetBytes(content);
        return new UploadedFile(fileName, bytes.Length, () => new MemoryStream(bytes));
    }

    private static SubmitClaimRequest Request(string? idempotencyKey, params UploadedFile[] uploads) =>
        new(idempotencyKey,
            PolicyNumber: "P-1001",
            Peril: PerilType.Water,
            IncidentDate: new DateOnly(2026, 12, 1),
            Description: "Wasserschaden in der Küche",
            Claimant: new Claimant("Hans Müller", "Hauptstr. 5", "44135", "Dortmund", "hans@mail.de", Phone: null),
            Files: uploads);
}
