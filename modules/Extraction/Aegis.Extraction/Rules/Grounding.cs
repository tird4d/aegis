using System.Globalization;
using System.Text.RegularExpressions;
using Aegis.Contracts.Models;
using Aegis.Extraction.Models;

namespace Aegis.Extraction.Rules;

// 4.11: every extracted value must come with a quote that really is in the safe text of the same file.
// If not, the field becomes null and its name goes into "unverified". A simple, exact way to catch
// hallucinations: we check the output against the source, not the model's reasoning (4.12).
// For dates and amounts the value must also be the one in the quote (4.17): the model once copied
// "10.12.2026" correctly and still answered 1012-12-10.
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
        if (quote.Length > 0 && Normalize(text).Contains(quote) && ValueIsInQuote(fact.Value, quote))
            return fact;

        unverified.Add(field);
        return null;
    }

    private static readonly CultureInfo German = CultureInfo.GetCultureInfo("de-DE");
    private static readonly string[] DateFormats = ["d.M.yyyy", "dd.MM.yyyy", "d.M.yy", "dd.MM.yy", "yyyy-MM-dd"];

    // We do not parse the quote. We write the value in every usual way and look for one of them.
    // Text (vendor, item) is not compared: the model may leave out a line break or an address.
    private static bool ValueIsInQuote<T>(T value, string quote) => value switch
    {
        DateOnly date => DateFormats.Any(format => ContainsNumber(quote, date.ToString(format, German)))
            || ContainsMonthName(quote, date),
        decimal amount => WaysToWrite(Math.Abs(amount)).Any(way => ContainsNumber(quote, way)),
        _ => true,
    };

    // "18. Dezember 2026", "18. Dez. 2026", "18. Dez 2026": day, the first three letters of the month, year.
    private static bool ContainsMonthName(string quote, DateOnly date)
    {
        var month = date.ToString("MMMM", German)[..3].ToLowerInvariant();
        return Regex.IsMatch(quote, $@"(?<!\d)0?{date.Day}\.?\s*{month}\w*\.?\s*{date.Year}(?!\d)");
    }

    // 1284.5 → "1.284,50", "1284,50", "1284.50"; only for whole amounts also "1.284" and "1284".
    private static IEnumerable<string> WaysToWrite(decimal amount)
    {
        string[] ways = [amount.ToString("N2", German), amount.ToString("F2", German), amount.ToString("F2", CultureInfo.InvariantCulture)];
        return amount == decimal.Truncate(amount) ? [.. ways, amount.ToString("N0", German), amount.ToString("F0", German)] : ways;
    }

    // Not inside a longer number: "900,00" is not in "1.900,00", "1.12.2026" is not in "11.12.2026".
    // Spaces after a dot or comma are allowed: OCR sometimes writes "10. 12. 2026".
    private static bool ContainsNumber(string quote, string number)
    {
        var pattern = Regex.Escape(number.ToLowerInvariant()).Replace(@"\.", @"\.\s*").Replace(",", @",\s*");
        return Regex.IsMatch(quote, $@"(?<!\d|\d[.,]){pattern}(?![.,]?\d)");
    }
}
