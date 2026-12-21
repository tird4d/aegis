using Aegis.Contracts.Messages;
using Aegis.Contracts.Models;
using Aegis.Reading.Handlers;
using Aegis.Reading.Models;

namespace Aegis.Reading.Tests;

public class ReadDocumentsHandlerTests
{
    private const string Invoice = "RECHNUNG Nr. 1000/2018. Fassadenarbeiten, Summe 5.498,25 EUR, Mehrwertsteuer 19 %.";

    private readonly FakeClaimReader claims = new();
    private readonly FakeLayoutAnalyzer analyzer = new();
    private readonly FakeReadStore files = new();
    private readonly FakeDocumentStore documents = new();
    private readonly ReadDocumentsHandler handler;
    private readonly Guid claimId = Guid.NewGuid();

    public ReadDocumentsHandlerTests()
    {
        handler = new ReadDocumentsHandler(claims, analyzer, files, documents);
    }

    [Fact]
    public async Task All_files_are_read_and_the_step_is_completed()
    {
        GivenClaimWithFiles(("f1", Invoice), ("f2", Invoice + " Seite 2"));

        await handler.HandleAsync(Message());

        Assert.Equal(2, documents.Documents.Count);
        Assert.Equal(2, files.Markdown.Count);
        Assert.Equal(StepStatus.Completed, documents.Step!.Status);
        Assert.Equal($"claims-read/{claimId}/f1.md", documents.Documents["f1"].ReadPath);
        Assert.Equal(correlationId, documents.Step.CorrelationId); // passed on for the Dispatcher
    }

    [Fact]
    public async Task Repeated_message_after_completion_reads_nothing()
    {
        GivenClaimWithFiles(("f1", Invoice));
        await handler.HandleAsync(Message());
        analyzer.Calls.Clear();

        await handler.HandleAsync(Message()); // the same message again

        Assert.Empty(analyzer.Calls);
    }

    [Fact]
    public async Task Retry_reads_only_the_files_not_read_yet()
    {
        GivenClaimWithFiles(("f1", Invoice), ("f2", Invoice + " Seite 2"));
        // An earlier try already stored f1, then crashed before the step was written.
        documents.Documents["f1"] = new DocumentRecord("f1", claimId, "f1.pdf", Path("f1"), "x", 1,
            ReadOutcome.Ok, null, DateTimeOffset.UtcNow);

        await handler.HandleAsync(Message());

        Assert.Single(analyzer.Calls);
        Assert.Equal(StepStatus.Completed, documents.Step!.Status);
    }

    [Fact]
    public async Task Broken_file_is_unreadable_and_the_others_are_still_read()
    {
        GivenClaimWithFiles(("f1", Invoice), ("f2", "BROKEN"));

        await handler.HandleAsync(Message());

        Assert.Equal(ReadOutcome.Ok, documents.Documents["f1"].Outcome);
        Assert.Equal(ReadOutcome.Unreadable, documents.Documents["f2"].Outcome);
        Assert.Equal("PDF is damaged.", documents.Documents["f2"].Reason);
        Assert.Null(documents.Documents["f2"].ReadPath);
        Assert.Equal(StepStatus.Completed, documents.Step!.Status);
    }

    [Fact]
    public async Task No_readable_file_means_needs_attention()
    {
        GivenClaimWithFiles(("f1", "BROKEN"));

        await handler.HandleAsync(Message());

        Assert.Equal(StepStatus.NeedsAttention, documents.Step!.Status);
        Assert.NotNull(documents.Step.Reason);
    }

    [Fact]
    public async Task Unknown_claim_throws_so_the_queue_retries()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => handler.HandleAsync(Message()));
    }

    // ---------- helpers ----------

    private readonly Guid correlationId = Guid.NewGuid();

    private ClaimReceived Message() => new(claimId, correlationId, Version: 1);

    private string Path(string fileId) => $"claims/{claimId}/{fileId}.pdf";

    // A claim with the given files: (fileId, content of the file).
    private void GivenClaimWithFiles(params (string FileId, string Content)[] items)
    {
        var claimFiles = items.Select(i =>
            new ClaimFile(i.FileId, $"{i.FileId}.pdf", "application/pdf", i.Content.Length, "sha", Path(i.FileId))).ToList();

        foreach (var (fileId, content) in items)
            files.Originals[Path(fileId)] = content;

        claims.Claims[claimId] = new Claim(claimId, claimId, Guid.NewGuid(), "P-1001", PerilType.Water,
            IncidentDate: null, Description: null, new Claimant("Hans Müller", null, null, null, null, null),
            claimFiles, DateTimeOffset.UtcNow);
    }
}
