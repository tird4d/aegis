using Aegis.Contracts.Models;
using Aegis.Review.Models;

namespace Aegis.Review.Rules;

public enum CheckLevel { Ok, Warning, Problem }

// One line under "Prüfungen": a tool result in plain German. Files = the documents it is about.
public record CheckItem(CheckLevel Level, string Title, string Text, IReadOnlyList<string> Files);

// Translates the reason codes of the tools (module 6) for the claims handler. Only texts, no new judgement.
// An unknown code (a new rule) is shown as it is, so it is never lost.
public static class CheckList
{
    public static IReadOnlyList<CheckItem> Build(ClaimReview review) =>
        [Coverage(review), .. Documents(review), .. Risks(review)];

    private static CheckItem Coverage(ClaimReview review)
    {
        if (ToolResults.Find(review.Run, "CheckCoverage") is not { } result)
            return NotRun("Deckung");

        var problems = result.Reasons.Select(code => code switch
        {
            "IncidentDateOutsidePolicyPeriod" => "Der Schadentag liegt nicht in der Vertragslaufzeit.",
            "PerilNotCovered" => "Diese Schadenart ist nicht versichert.",
            "PolicyNotFound" => "Der Vertrag wurde nicht gefunden.",
            "IncidentDateMissing" => "Der Schadentag fehlt.",
            "IncidentDateWithinPolicyPeriod" or "PerilCovered" => null,
            _ => code,
        }).OfType<string>().ToList();

        return result.Verdict switch
        {
            "Covered" => new(CheckLevel.Ok, "Deckung", "Die Schadenart ist versichert, der Schadentag liegt in der Vertragslaufzeit.", []),
            "NotCovered" => new(CheckLevel.Problem, "Keine Deckung", string.Join(" ", problems), []),
            _ => new(CheckLevel.Warning, "Deckung unklar", string.Join(" ", problems), []),
        };
    }

    private static IEnumerable<CheckItem> Documents(ClaimReview review)
    {
        // From the files themselves, not from the tool: true even if the model skipped the tool.
        var newCopy = review.Documents.Where(d => d.NeedsNewCopy).ToList();
        if (newCopy.Count > 0)
            yield return new(CheckLevel.Warning, "Nicht alle Dateien sind gut lesbar",
                "Ihr Inhalt fehlt möglicherweise in der Prüfung und in der Berechnung.", newCopy.Select(d => d.FileId).ToList());

        if (ToolResults.Find(review.Run, "ListMissingDocuments") is not { } result)
        {
            yield return NotRun("Pflichtunterlagen");
            yield break;
        }

        var missing = result.Reasons.Where(code => code != "BetterCopyNeeded").ToList();
        if (missing.Count == 0)
            yield return new(CheckLevel.Ok, "Pflichtunterlagen", "Alle Unterlagen, die für diese Schadenart nötig sind, liegen vor.", []);
        foreach (var code in missing)
            yield return new(CheckLevel.Warning, "Unterlage fehlt", code switch
            {
                "MissingInvoiceOrEstimate" => "Es fehlt eine Rechnung oder ein Kostenvoranschlag.",
                "MissingPoliceReport" => "Es fehlt der Polizeibericht.",
                "MissingReceipt" => "Es fehlt ein Kaufbeleg.",
                "MissingPhoto" => "Es fehlt ein Foto des Schadens.",
                _ => code,
            }, []);
    }

    private static IEnumerable<CheckItem> Risks(ClaimReview review)
    {
        if (ToolResults.Find(review.Run, "CheckRiskSignals") is not { } result)
            return [NotRun("Auffälligkeiten")];
        if (result.Reasons.Count == 0)
            return [new(CheckLevel.Ok, "Auffälligkeiten", "Die festen Regeln haben nichts gefunden.", [])];

        var inputs = ToolResults.ToJson(result);
        return result.Reasons.Select(code =>
        {
            var (title, text) = RiskText(code);
            return new CheckItem(CheckLevel.Warning, title, text, ToolResults.FilesOf(inputs, code).ToList());
        });
    }

    // Also used as a short label at the file itself.
    public static (string Title, string Text) RiskText(string code) => code switch
    {
        "PossibleDuplicateInvoice" => ("Rechnung vermutlich doppelt", "Gleiches Datum und gleicher Betrag. Zählen Sie nur eine davon."),
        "SameFileInOtherClaim" => ("Datei aus anderem Fall", "Dieselbe Datei wurde schon in einem anderen Fall eingereicht."),
        "InvoiceDateBeforeIncident" => ("Rechnung älter als der Schaden", "Das Rechnungsdatum liegt vor dem Schadentag."),
        "IncidentSoonAfterPolicyStart" => ("Schaden kurz nach Vertragsbeginn", "Der Vertrag war am Schadentag weniger als 30 Tage alt."),
        "UnverifiedOrUnclassified" => ("Werte nicht bestätigt", "Ein Wert steht nicht wörtlich im Dokument, oder die Art des Dokuments ist unbekannt."),
        _ => (code, ""),
    };

    // Only runs from before spec 10, when a tool the model skipped left no result (I.24).
    private static CheckItem NotRun(string title) =>
        new(CheckLevel.Warning, title, "Zu dieser Prüfung gibt es kein Ergebnis. Bitte prüfen Sie selbst.", []);
}
