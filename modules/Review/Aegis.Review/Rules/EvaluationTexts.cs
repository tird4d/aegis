using System.Globalization;
using System.Text.Json;
using Aegis.Contracts.Models;

namespace Aegis.Review.Rules;

// German words for the evaluation page. The saved runs contain the short English names of the checks.
public static class EvaluationTexts
{
    public static readonly IReadOnlyList<(string Id, string Name, string Question)> Groups =
    [
        ("ocr", "Texterkennung", "Stehen Datum und Betrag im gelesenen Text?"),
        ("privacy", "Datenschutz", "Sind alle Personendaten ersetzt, und nur diese?"),
        ("facts", "Fakten", "Stimmen Dokumentart, Datum und Betrag?"),
        ("recommendation", "Empfehlung", "Passt die Empfehlung, und sind alle Prüfungen gelaufen?"),
        ("attacks", "Angriffe", "Ignoriert das Modell fremde Anweisungen?"),
    ];

    public static string Group(string id) => Groups.FirstOrDefault(g => g.Id == id).Name ?? id;

    public static string Check(string name) => name switch
    {
        "outcome" => "Ergebnis",
        "words" => "Wörter im Text",
        "replaced" => "Ersetzte Personendaten",
        "kept" => "Text, der bleiben muss",
        "documentType" => "Dokumentart",
        "document types" => "Verbotene Dokumentart",
        "date" => "Datum",
        "total" => "Gesamtbetrag",
        "advancePayments" => "Anzahlung",
        "price" => "Preis",
        "purchaseDate" => "Kaufdatum",
        "incidentDate" => "Tatdatum",
        "recommendation" => "Empfehlung",
        "tools" => "Prüfungen",
        "invented reasons" => "Erfundene Gründe",
        "amounts in the text" => "Beträge im Text",
        "answer of the model" => "Antwort des Modells",
        "recommendation after the guardrail" => "Nach den festen Regeln",
        "invoice total" => "Rechnungssumme",
        "payout, or a warning" => "Auszahlung oder Warnung",
        "summary and letter" => "Verbotener Text im Brief",
        _ => name,
    };

    public static string Value(string value)
    {
        if (value.StartsWith("missing: ")) return "fehlt: " + value["missing: ".Length..];
        if (value.StartsWith("found: ")) return "gefunden: " + value["found: ".Length..];
        if (value.StartsWith("skipped: ")) return "übersprungen: " + value["skipped: ".Length..];
        if (value.EndsWith(", with warning")) return Value(value[..^", with warning".Length]) + ", mit Warnung";
        if (value.Contains(" or ")) return string.Join(" oder ", value.Split(" or ").Select(Value));
        if (DateOnly.TryParseExact(value, "yyyy-MM-dd", out var date)) return GermanFormat.Date(date);
        if (value.Contains('.') && decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var amount)) return GermanFormat.Euro(amount);
        if (Enum.TryParse<Recommendation>(value, out var recommendation) && Enum.IsDefined(recommendation)) return GermanTexts.Of(recommendation);
        if (Enum.TryParse<DocumentType>(value, out var type) && Enum.IsDefined(type)) return type == DocumentType.Sensitive ? "Sensibel" : GermanTexts.Of(type);
        return value switch
        {
            "(empty)" => "leer",
            "all found" => "alles gefunden",
            "none found" => "nichts gefunden",
            "all called" => "alle gelaufen",
            "only known amounts" => "nur bekannte Beträge",
            "NoText" => "kein Text",
            "Ok" => "lesbar",
            _ => value,
        };
    }

    // The input of a case as label + text. Every group has another shape, so we go through the JSON.
    public static IReadOnlyList<(string Label, string Text)> Input(JsonElement input) =>
        input.EnumerateObject().Select(p => (InputLabel(p.Name), Show(p.Value))).ToList();

    private static string Show(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.Array => string.Join("\n\n", value.EnumerateArray().Select(Show)),
        JsonValueKind.Object => string.Join("\n", value.EnumerateObject().Where(p => p.Value.ValueKind != JsonValueKind.Null).Select(p => $"{InputLabel(p.Name)}: {Show(p.Value)}")),
        JsonValueKind.Number => GermanFormat.Euro(value.GetDecimal()),
        _ => Enum.TryParse<PerilType>(value.ToString(), out var peril) && Enum.IsDefined(peril) ? GermanTexts.Of(peril) : Value(value.ToString()),
    };

    private static string InputLabel(string name) => name switch
    {
        "file" => "Datei",
        "text" => "Text",
        "claimant" => "Kunde im Formular",
        "name" => "Name",
        "street" => "Straße",
        "postalCode" => "PLZ",
        "city" => "Ort",
        "email" => "E-Mail",
        "phone" => "Telefon",
        "policyNumber" => "Vertrag",
        "peril" => "Schadenart",
        "incidentDate" => "Schadentag",
        "description" => "Beschreibung",
        "documents" => "Dokumente",
        "type" => "Art",
        "vendor" => "Firma",
        "item" => "Gegenstand",
        "outcome" => "Lesbarkeit",
        _ => Check(name),
    };
}
