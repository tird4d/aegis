namespace Aegis.Privacy.Models;

// Kinds of personal data we replace. Each kind gets its own token, e.g. [PERSON_1], [EMAIL_1] (3.7).
public enum PiiType
{
    Person,
    Address,   // street and house number; postal code and city stay (3.8)
    Email,
    Phone,
    Iban,
    TaxId,     // German VAT id (USt-IdNr.)
    Policy,    // policy number of the claimant
}

// Which detection layer found it (3.1). Used by the priority rules (3.5) and stored for traceability.
public enum PiiSource
{
    Known,     // value from the claim form
    Regex,
    Language,  // Azure AI Language PII
}

// One piece of personal data found in a text: where it is (Start, Length) and what it is.
// Detectors only find; replacing is a separate step (3.3).
public record PiiEntity(PiiType Type, int Start, int Length, string Text, PiiSource Source)
{
    // First position after the entity, so text[Start..End] == Text.
    public int End => Start + Length;
}
