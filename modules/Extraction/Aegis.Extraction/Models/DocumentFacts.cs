using System.ComponentModel;

namespace Aegis.Extraction.Models;

// What the LLM returns for each document type (4.9). The JSON schema for the model is built
// from these records (4.10): one definition. [Description] text goes into the schema, so the exact
// meaning of a field is written here, next to the field (lesson from the test call in T5.1).

// Step 1: the type of one document.
public record Classification(DocumentType DocumentType);

// Step 2, per type. Invoice and estimate share one shape.
public record InvoiceFacts(
    [property: Description("Company that issued the document.")]
    Fact<string>? Vendor,
    [property: Description("Date of the invoice or estimate.")]
    Fact<DateOnly>? Date,
    // Not "gross before advance payments": that number is often not written on the invoice, and the
    // model must not calculate (T5.6). So: the final amount as written, and advance payments apart.
    [property: Description("Final amount of the document as written (Rechnungssumme, Gesamtbetrag, Endbetrag), in euro.")]
    Fact<decimal>? Total,
    [property: Description("Advance payments already made (Abschlagszahlungen, Anzahlung), in euro, if written.")]
    Fact<decimal>? AdvancePayments);

public record ReceiptFacts(
    [property: Description("What was bought.")]
    Fact<string>? Item,
    [property: Description("Price paid in euro.")]
    Fact<decimal>? Price,
    [property: Description("Date of purchase.")]
    Fact<DateOnly>? PurchaseDate);

public record PoliceReportFacts(
    [property: Description("Date of the incident, not the date of the report.")]
    Fact<DateOnly>? IncidentDate);
