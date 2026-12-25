using Aegis.Contracts.Models;
using System.Text.RegularExpressions;
using Aegis.Extraction.Models;

namespace Aegis.Extraction.Rules;

// 4.11: every extracted value must come with a quote that really is in the safe text of the same file.
// If not, the field becomes null and its name goes into "unverified". A simple, exact way to catch
// hallucinations: we check the output against the source, not the model's reasoning (4.12).
public static class Grounding
{
    // Comments are opened, not removed: module 2 writes page headers as <!-- PageHeader: Firma GmbH -->,
    // and the company name often stands only there.
    private static readonly Regex HtmlTag = new("<!--|-->|<[^>]+>");
    private static readonly Regex Spaces = new(@"\s+");

    public static InvoiceFacts Check(InvoiceFacts facts, string text, List<string> unverified) => new(
        Keep(facts.Vendor, "vendor", text, unverified),
        Keep(facts.Date, "date", text, unverified),
        Keep(facts.Total, "total", text, unverified),
        Keep(facts.AdvancePayments, "advancePayments", text, unverified));

    public static ReceiptFacts Check(ReceiptFacts facts, string text, List<string> unverified) => new(
        Keep(facts.Item, "item", text, unverified),
        Keep(facts.Price, "price", text, unverified),
        Keep(facts.PurchaseDate, "purchaseDate", text, unverified));

    public static PoliceReportFacts Check(PoliceReportFacts facts, string text, List<string> unverified) => new(
        Keep(facts.IncidentDate, "incidentDate", text, unverified));

    // Tables come as HTML from module 2, so "Summe:</td><td>5.498,25 €" must match the quote "Summe: 5.498,25 €":
    // tags become spaces, then all whitespace is one space, then lower case.
    public static string Normalize(string text) =>
        Spaces.Replace(HtmlTag.Replace(text, " "), " ").Trim().ToLowerInvariant();

    private static Fact<T>? Keep<T>(Fact<T>? fact, string field, string text, List<string> unverified)
    {
        if (fact is null)
            return null;   // not in the document: fine, nothing to check

        var quote = Normalize(fact.Quote);
        if (quote.Length > 0 && Normalize(text).Contains(quote))
            return fact;

        unverified.Add(field);
        return null;
    }
}
