using System.Globalization;
using Aegis.Contracts.Models;
using Aegis.Review.Models;

namespace Aegis.Review.Rules;

// The letter to the customer: one fixed template per decision (7.4), so it always matches the decision,
// and every amount and date comes from C#, not from an LLM. The human can edit the text.
// The name stays a token here; LetterRenderer puts it in when the letter is shown (7.3).
public static class LetterTemplates
{
    // Fixed culture: the letter must look the same on every machine.
    private static readonly CultureInfo German = CultureInfo.GetCultureInfo("de-DE");

    public static string Build(HumanDecision decision, ClaimReview review, decimal? amount, IReadOnlyList<ReviewDocument> countedInvoices)
    {
        var body = decision switch
        {
            HumanDecision.Approve => Approve(review, amount ?? 0, countedInvoices),
            HumanDecision.RequestDocuments => RequestDocuments(review),
            _ => $"wir haben {Damage(review)} geprüft. Auf Grundlage der eingereichten Unterlagen können wir die Kosten leider nicht übernehmen."
                 + "\n\nWenn Sie Fragen haben, melden Sie sich bitte bei uns.",
        };
        // "Guten Tag": we do not know if the customer is Frau or Herr, and we do not guess.
        return $"Guten Tag {LetterRenderer.CustomerToken},\n\n{body}\n\nMit freundlichen Grüßen\nIhr Schaden-Team";
    }

    private static string Approve(ClaimReview review, decimal amount, IReadOnlyList<ReviewDocument> invoices)
    {
        var text = $"wir haben {Damage(review)} geprüft und übernehmen die Kosten.";
        if (invoices.Count > 0)
            text += "\n\nDiese Rechnungen haben wir berücksichtigt:\n" + string.Join("\n", invoices.Select(InvoiceLine));
        text += $"\n\nWir überweisen Ihnen {Euro(amount)}.";

        // Only if it is true: the human may have typed another amount.
        if (review.Payout is { Deductible: > 0 } payout && invoices.Sum(i => i.InvoiceTotal) - payout.Deductible == amount)
            text += $" Die Selbstbeteiligung von {Euro(payout.Deductible)} ist bereits abgezogen.";
        return text;
    }

    private static string RequestDocuments(ClaimReview review)
    {
        var missing = ToolResults.Find(review.Run, "ListMissingDocuments")?.Reasons ?? [];
        var items = missing.Select(MissingDocument).OfType<string>()
            .Concat(review.Documents.Where(d => d.NeedsNewCopy).Select(d => $"eine besser lesbare Kopie der Datei {d.FileName}"))
            .DefaultIfEmpty("weitere Unterlagen zu Ihrem Schaden");
        return $"vielen Dank für Ihre Schadenmeldung. Für die Prüfung brauchen wir noch:\n{string.Join("\n", items.Select(i => "- " + i))}"
               + "\n\nBitte senden Sie uns die Unterlagen in den nächsten 14 Tagen.";
    }

    private static string? MissingDocument(string code) => code switch
    {
        "MissingInvoiceOrEstimate" => "eine Rechnung oder einen Kostenvoranschlag",
        "MissingPoliceReport" => "den Polizeibericht",
        "MissingReceipt" => "einen Kaufbeleg",
        "MissingPhoto" => "ein Foto des Schadens",
        _ => null,   // e.g. BetterCopyNeeded: the files are listed by name
    };

    private static string InvoiceLine(ReviewDocument document)
    {
        var invoice = document.Facts!.Invoice;
        var date = invoice?.Date is { } d ? $" vom {Date(d.Value)}" : "";
        return $"- {invoice?.Vendor?.Value ?? document.FileName}{date}: {Euro(document.InvoiceTotal)}";
    }

    private static string Damage(ClaimReview review)
    {
        var peril = review.Run.Input.Peril switch
        {
            PerilType.Water => "Ihren Wasserschaden",
            PerilType.Fire => "Ihren Brandschaden",
            PerilType.Theft => "Ihren Diebstahlschaden",
            _ => "Ihren Schaden",
        };
        return review.Run.Input.IncidentDate is { } date ? $"{peril} vom {Date(date)}" : peril;
    }

    private static string Date(DateOnly date) => date.ToString("dd.MM.yyyy", German);
    private static string Euro(decimal amount) => amount.ToString("N2", German) + " €";
}
