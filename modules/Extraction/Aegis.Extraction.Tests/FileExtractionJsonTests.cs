using Aegis.Contracts.Models;
using System.Text.Json;
using Aegis.Contracts.Json;
using Aegis.Extraction.Models;

namespace Aegis.Extraction.Tests;

public class FileExtractionJsonTests
{
    private static readonly FileExtraction Cologne = new(
        Id: "0a0b677d4b779ac2", ClaimId: Guid.NewGuid(), FileName: "handwerkerrechnung-koeln.pdf",
        DocumentType.Invoice,
        Invoice: new InvoiceFacts(
            Vendor: new Fact<string>("Bauunternehmung Muster", "Bauunternehmung Muster"),
            Date: new Fact<DateOnly>(new DateOnly(2018, 2, 10), "Datum: 10.02.2018"),
            Total: null, AdvancePayments: null),
        Receipt: null, PoliceReport: null,
        Unverified: ["total"],
        PromptVersion: "invoice@1a2b3c4d", Model: "gpt-5.4-mini-2026-03-17",
        InputTokens: 1022, OutputTokens: 73, ExtractedAt: DateTimeOffset.UtcNow);

    [Fact]
    public void Stored_json_is_readable_camel_case_with_enums_and_dates_as_text()
    {
        var json = JsonSerializer.Serialize(Cologne, AegisJson.Options);

        Assert.Contains("\"documentType\":\"Invoice\"", json);
        Assert.Contains("\"value\":\"2018-02-10\"", json);
        Assert.Contains("\"total\":null", json);
        Assert.Contains("\"type\":\"file\"", json);
    }

    [Fact]
    public void Json_round_trip_keeps_every_value()
    {
        var json = JsonSerializer.Serialize(Cologne, AegisJson.Options);

        var back = JsonSerializer.Deserialize<FileExtraction>(json, AegisJson.Options)!;

        Assert.Equal(Cologne.Invoice, back.Invoice);
        Assert.Equal(Cologne.Unverified, back.Unverified);
        Assert.Equal(DocumentType.Invoice, back.DocumentType);
    }
}
