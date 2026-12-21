using Aegis.Contracts.Messages;
using Aegis.Contracts.Models;
using Aegis.Privacy.Handlers;
using Aegis.Privacy.Models;

namespace Aegis.Privacy.Tests;

public class RedactClaimHandlerTests
{
    private static readonly Guid ClaimId = Guid.NewGuid();
    private static readonly Guid CorrelationId = Guid.NewGuid();

    // Shortened markdown of the Cologne invoice, as module 2 stored it.
    private const string Invoice = """
        Bauunternehmung Muster
        Max Mustermann
        Hauptstr. 100
        50000 Köln
        Tel. 0221 - 12 3456 78
        kontakt@muster.de

        ![Bauunternehmung Muster GmbH-Postfach 1234 - 50000 Köln Frau Julia Musterfrau Müllerstr. 100 51000 Köln](figures/1.2)

        <td>Rechnungssumme / Restzahlung:</td><td>4.162,92 €</td>

        <!-- PageFooter: Max Mustermann - Hauptstr. 100 - 50000 Köln - UID-Nummer: DE12345678 -->
        """;

    private readonly FakeClaimReader claims = new();
    private readonly FakeReadResults readResults = new();
    private readonly FakePiiDetector detector = new();
    private readonly FakeSafeStore safeFiles = new();
    private readonly FakeContextStore contexts = new();
    private readonly FakeVaultStore vault = new();
    private readonly RedactClaimHandler handler;

    public RedactClaimHandlerTests()
    {
        handler = new RedactClaimHandler(claims, readResults, detector, safeFiles, contexts, vault);

        claims.Claims[ClaimId] = new Claim(ClaimId, ClaimId, CorrelationId, "HR-2018-004711", PerilType.Water,
            IncidentDate: new DateOnly(2018, 1, 15),
            Description: "Wasserschaden in der Wohnung von Julia Musterfrau, Fassade beschädigt.",
            new Claimant("Julia Musterfrau", "Müllerstr. 100", "51000", "Köln", "julia@example.de", "0221 555 12 34"),
            Files: [], ReceivedAt: DateTimeOffset.UtcNow);

        AddFile("f1", ReadOutcome.Ok, Invoice);

        // What the Language service found in the test call (spec 04, T4.1): the craftsman and the company.
        detector.Persons.Add("Max Mustermann");
        detector.Organizations.Add("Muster GmbH");
    }

    private void AddFile(string fileId, ReadOutcome outcome, string? markdown)
    {
        var readPath = markdown is null ? null : $"claims-read/{ClaimId}/{fileId}.md";
        readResults.Documents.Add(new DocumentRecord(fileId, ClaimId, $"{fileId}.pdf", $"claims/{ClaimId}/{fileId}.pdf",
            readPath, Pages: 1, outcome, Reason: null, DateTimeOffset.UtcNow));
        if (readPath is not null)
            readResults.Markdown[readPath] = markdown!;
    }

    private Task Handle() => handler.HandleAsync(new ClaimRead(ClaimId, CorrelationId, Version: 1));

    [Fact]
    public async Task The_safe_invoice_contains_no_personal_data_but_keeps_amounts_cities_and_companies()
    {
        await Handle();

        var safe = safeFiles.Files[$"claims-safe/{ClaimId}/f1.md"];
        foreach (var pii in new[] { "Julia", "Musterfrau", "Müllerstr", "Max Mustermann", "0221", "kontakt@muster.de", "DE12345678" })
            Assert.DoesNotContain(pii, safe);

        Assert.Contains("4.162,92 €", safe);
        Assert.Contains("51000 Köln", safe);
        Assert.Contains("Bauunternehmung Muster GmbH", safe);
    }

    [Fact]
    public async Task The_claimant_has_the_same_token_in_the_file_and_in_the_form()
    {
        await Handle();

        var julia = Assert.Single(vault.Vault!.Entries, e => e.Value == "Julia Musterfrau");
        Assert.Contains(julia.Token, safeFiles.Files.Values.Single());
        Assert.Contains(julia.Token, contexts.Form!.Description);
        Assert.Contains(julia.Token, contexts.Files["f1"].Tokens);
    }

    [Fact]
    public async Task The_form_keeps_only_allowed_fields_and_the_step_is_completed()
    {
        await Handle();

        var form = contexts.Form!;
        Assert.Equal("HR-2018-004711", form.PolicyNumber);
        Assert.Equal("Köln", form.City);
        Assert.DoesNotContain("Musterfrau", form.Description);

        Assert.Equal(StepStatus.Completed, contexts.Step!.Status);
        Assert.Equal(CorrelationId, contexts.Step.CorrelationId);
    }

    [Fact]
    public async Task Files_without_text_are_skipped()
    {
        AddFile("f2", ReadOutcome.NoText, "");
        AddFile("f3", ReadOutcome.Unreadable, markdown: null);

        await Handle();

        Assert.Equal(["f1"], contexts.Files.Keys);
    }

    [Fact]
    public async Task When_detection_fails_nothing_is_stored()
    {
        detector.Fail = true;

        await Assert.ThrowsAsync<HttpRequestException>(Handle);

        Assert.Null(vault.Vault);
        Assert.Empty(safeFiles.Files);
        Assert.Null(contexts.Step);
    }

    [Fact]
    public async Task A_completed_claim_is_not_done_again()
    {
        contexts.Step = new ClaimStep("step", ClaimId, CorrelationId, StepStatus.Completed, null, 1, DateTimeOffset.UtcNow);

        await Handle();

        Assert.Empty(safeFiles.Files);
    }
}
