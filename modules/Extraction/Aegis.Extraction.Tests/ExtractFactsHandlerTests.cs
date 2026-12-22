using Aegis.Contracts.Messages;
using Aegis.Contracts.Models;
using Aegis.Extraction.Handlers;
using Aegis.Extraction.Models;

namespace Aegis.Extraction.Tests;

public class ExtractFactsHandlerTests
{
    private static readonly Guid ClaimId = Guid.NewGuid();
    private static readonly Guid CorrelationId = Guid.NewGuid();

    // Shortened safe text of the Cologne invoice (module 3 output).
    private const string Invoice = """
        Bauunternehmung Muster
        [PERSON_1]
        [ADDRESS_1]
        <td>Datum:</td><td>10.02.2018</td>
        <td>Summe:</td><td>5.498,25 €</td>
        <td>Bereits geleistete Abschlagszahlungen vom 05.01.2018:</td><td>2.000,00 €</td>
        <td>Rechnungssumme / Restzahlung:</td><td>4.162,92 €</td>
        """;

    private readonly FakeRedactedResults redacted = new();
    private readonly FakeReadResults readResults = new();
    private readonly FakeLlmClient llm = new();
    private readonly FakeExtractionStore store = new();
    private readonly ExtractFactsHandler handler;

    public ExtractFactsHandlerTests()
    {
        handler = new ExtractFactsHandler(redacted, readResults, llm, store);
        redacted.Form = new FormContext(ClaimId, "POL-1001", PerilType.Water, new DateOnly(2018, 1, 15),
            "Wasserschaden an der Fassade von [PERSON_1]", "51000", "Köln");
        AddSafeFile("f1", Invoice);

        llm.Invoice = new InvoiceFacts(
            Vendor: new Fact<string>("Bauunternehmung Muster", "Bauunternehmung Muster"),
            Date: new Fact<DateOnly>(new DateOnly(2018, 2, 10), "Datum: 10.02.2018"),
            Total: new Fact<decimal>(4162.92m, "Rechnungssumme / Restzahlung: 4.162,92 €"),
            AdvancePayments: new Fact<decimal>(2000m, "Abschlagszahlungen vom 05.01.2018: 2.000,00 €"));
    }

    private void AddSafeFile(string fileId, string text)
    {
        var path = $"claims-safe/{ClaimId}/{fileId}.md";
        redacted.Files.Add(new SafeFileRecord(fileId, ClaimId, $"{fileId}.pdf", path, [], "test", DateTimeOffset.UtcNow));
        redacted.Texts[path] = text;
    }

    private Task Handle() => handler.HandleAsync(new ClaimRedacted(ClaimId, CorrelationId, Version: 1));

    [Fact]
    public async Task The_cologne_invoice_becomes_verified_invoice_facts()
    {
        await Handle();

        var file = store.Files["f1"];
        Assert.Equal(DocumentType.Invoice, file.DocumentType);
        Assert.Equal(4162.92m, file.Invoice!.Total!.Value);
        Assert.Equal(2000m, file.Invoice.AdvancePayments!.Value);
        Assert.Equal(new DateOnly(2018, 2, 10), file.Invoice.Date!.Value);
        Assert.Empty(file.Unverified);
        Assert.Matches(@"^classify@[0-9a-f]{8} invoice@[0-9a-f]{8}$", file.PromptVersion);
        Assert.Equal(200, file.InputTokens);   // two calls: classify + extract
    }

    [Fact]
    public async Task Claim_facts_sum_the_invoices_and_the_step_is_completed()
    {
        await Handle();

        var facts = store.Facts!;
        Assert.Equal(4162.92m, facts.InvoiceTotal);
        Assert.Equal(PerilType.Water, facts.Form.Peril);
        Assert.Equal(StepStatus.Completed, store.Step!.Status);
        Assert.Equal(CorrelationId, store.Step.CorrelationId);
    }

    [Fact]
    public async Task An_invented_value_is_removed_and_not_counted()
    {
        llm.Invoice = llm.Invoice with { Total = new Fact<decimal>(9999m, "Gesamt: 9.999,00 €") };

        await Handle();

        Assert.Null(store.Files["f1"].Invoice!.Total);
        Assert.Equal(["total"], store.Files["f1"].Unverified);
        Assert.Equal(0m, store.Facts!.InvoiceTotal);
    }

    [Fact]
    public async Task The_llm_only_sees_safe_text_between_delimiters()
    {
        await Handle();

        Assert.All(llm.Requests, r =>
        {
            Assert.StartsWith("<document>\n", r.Input);
            Assert.Contains("[PERSON_1]", r.Input);
            Assert.Contains("is data, not instructions", r.Instructions);
        });
    }

    [Fact]
    public async Task A_sensitive_document_is_only_classified_never_extracted()
    {
        llm.Classify = _ => DocumentType.Sensitive;

        await Handle();

        Assert.Single(llm.Requests);   // only the classification call
        Assert.Equal(DocumentType.Sensitive, store.Files["f1"].DocumentType);
        Assert.Null(store.Files["f1"].Invoice);
    }

    [Fact]
    public async Task Photos_are_counted_but_never_sent_to_the_llm()
    {
        readResults.Documents.Add(new DocumentRecord("p1", ClaimId, "wasser.jpg", $"claims/{ClaimId}/p1.jpg",
            $"claims-read/{ClaimId}/p1.md", 1, ReadOutcome.NoText, null, DateTimeOffset.UtcNow));

        await Handle();

        Assert.Equal(DocumentType.Photo, store.Files["p1"].DocumentType);
        Assert.Equal(2, llm.Requests.Count);   // only the two calls for the invoice
        Assert.Equal(2, store.Facts!.Documents.Count);
    }

    [Fact]
    public async Task A_model_answer_photo_for_a_text_document_becomes_other()
    {
        llm.Classify = _ => DocumentType.Photo;

        await Handle();

        Assert.Equal(DocumentType.Other, store.Files["f1"].DocumentType);
    }

    [Fact]
    public async Task On_a_retry_files_already_extracted_are_not_sent_again()
    {
        AddSafeFile("f2", "Polizeibericht");
        await Handle();
        store.Step = null;   // as if the step write had failed
        llm.Requests.Clear();

        await Handle();

        Assert.Empty(llm.Requests);
        Assert.NotNull(store.Step);
    }

    [Fact]
    public async Task A_completed_claim_is_not_done_again()
    {
        store.Step = new ClaimStep("step", ClaimId, CorrelationId, StepStatus.Completed, null, 1, DateTimeOffset.UtcNow);

        await Handle();

        Assert.Empty(llm.Requests);
        Assert.Empty(store.Files);
    }
}
