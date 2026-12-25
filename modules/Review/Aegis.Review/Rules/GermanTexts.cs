using Aegis.Contracts.Models;
using Aegis.Review.Models;

namespace Aegis.Review.Rules;

// German names for the enums and codes the panel shows. One place, so the pages contain no translations.
public static class GermanTexts
{
    public static string Of(Recommendation value) => value switch
    {
        Recommendation.Approve => "Genehmigen",
        Recommendation.RequestDocuments => "Unterlagen anfordern",
        _ => "Fachlich prüfen",
    };

    public static string Of(HumanDecision value) => value switch
    {
        HumanDecision.Approve => "Genehmigen",
        HumanDecision.Reject => "Ablehnen",
        _ => "Unterlagen anfordern",
    };

    public static string Of(PerilType value) => value switch
    {
        PerilType.Water => "Wasserschaden",
        PerilType.Fire => "Brandschaden",
        PerilType.Theft => "Diebstahl",
        _ => value.ToString(),
    };

    // One document for the customer: "Rechnung". Only the types of RequiredDocuments are needed.
    public static string Of(DocumentType value) => value switch
    {
        DocumentType.Invoice => "Rechnung",
        DocumentType.Estimate => "Kostenvoranschlag",
        DocumentType.Receipt => "Kaufbeleg",
        DocumentType.PoliceReport => "Polizeiliche Anzeige",
        DocumentType.Photo => "Foto vom Schaden",
        _ => "Sonstiges",
    };

    // The group of a file in the list of documents. A file nobody could read has no type.
    public static string Group(ReviewDocument document) => document switch
    {
        { Outcome: ReadOutcome.Unreadable } => "Nicht lesbar",
        { Facts: null } => "Noch nicht ausgewertet",
        _ => document.Facts.DocumentType switch
        {
            DocumentType.Invoice => "Rechnungen",
            DocumentType.Estimate => "Kostenvoranschläge",
            DocumentType.Receipt => "Kaufbelege",
            DocumentType.PoliceReport => "Polizeiberichte",
            DocumentType.Photo => "Fotos",
            _ => "Sonstige",
        },
    };

    public static string Of(QueueStatus value) => value switch
    {
        QueueStatus.Open => "Zu entscheiden",
        QueueStatus.Stuck => "Hängt fest",
        QueueStatus.Running => "In Verarbeitung",
        _ => "Entschieden",
    };

    // Short hint in the queue.
    public static string MissingDocument(string code) => code switch
    {
        "MissingInvoiceOrEstimate" => "Rechnung fehlt",
        "MissingPoliceReport" => "Polizeibericht fehlt",
        "MissingReceipt" => "Kaufbeleg fehlt",
        "MissingPhoto" => "Foto fehlt",
        "BetterCopyNeeded" => "Datei schlecht lesbar",
        _ => code,
    };

    public static string Error(string code) => code switch
    {
        "AmountRequired" => "Bitte geben Sie einen Betrag über 0 € ein.",
        "NoteRequired" => "Bitte geben Sie eine Begründung ein.",
        "AlreadyDecided" => "Dieser Fall wurde schon entschieden. Bitte laden Sie die Seite neu.",
        "AgentNotFinished" => "Die Prüfung läuft noch.",
        _ => code,
    };

    public static string Guardrail(string code) => code switch
    {
        "ApproveButNotCovered" => "keine Deckung",
        "ApproveButDocumentsMissing" => "Unterlagen fehlen",
        "ApproveDespiteRiskSignals" => "Auffälligkeiten",
        "ApproveButNothingToPay" => "keine berechnete Auszahlung",
        _ => code,
    };
}
