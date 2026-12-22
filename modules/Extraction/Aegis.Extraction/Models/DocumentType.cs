namespace Aegis.Extraction.Models;

// Closed list of document types (4.4). With a strict schema the model can only answer one of these.
public enum DocumentType
{
    Invoice,       // Rechnung
    Estimate,      // Kostenvoranschlag; same fields as an invoice
    Receipt,       // Kassenbon / Kaufbeleg
    PoliceReport,  // Polizeibericht / Anzeige
    Photo,         // no text (module 2: NoText); never sent to the LLM, never chosen by it (4.8)
    Other,         // unknown type: no fields, label "unclassified" (4.5)
    Sensitive,     // e.g. medical report: no extraction at all (4.6, GDPR art. 9)
}
