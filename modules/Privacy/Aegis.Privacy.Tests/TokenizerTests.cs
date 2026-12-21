using Aegis.Privacy.Models;
using Aegis.Privacy.Rules;

namespace Aegis.Privacy.Tests;

public class TokenizerTests
{
    // Finds each part in the text and builds the entity, so tests stay short.
    private static IReadOnlyList<PiiEntity> Entities(string text, params (string Part, PiiType Type)[] parts) =>
        parts.Select(p => new PiiEntity(p.Type, text.IndexOf(p.Part, StringComparison.Ordinal), p.Part.Length, p.Part, PiiSource.Known))
             .OrderBy(e => e.Start)
             .ToList();

    [Fact]
    public void Replaces_entities_with_typed_tokens()
    {
        const string text = "Frau Julia Musterfrau, Müllerstr. 100, 51000 Köln";
        var tokenizer = new Tokenizer();

        var safe = tokenizer.Replace(text, Entities(text, ("Julia Musterfrau", PiiType.Person), ("Müllerstr. 100", PiiType.Address)));

        Assert.Equal("Frau [PERSON_1], [ADDRESS_1], 51000 Köln", safe);
    }

    [Fact]
    public void The_same_person_gets_the_same_token_in_every_file()
    {
        var tokenizer = new Tokenizer();
        const string invoice = "Rechnung an Frau Julia Musterfrau, Müllerstr.100";
        const string letter = "Sehr geehrte Frau MUSTERFRAU, wir haben Max Mustermann beauftragt. Müllerstr. 100";

        var safeInvoice = tokenizer.Replace(invoice, Entities(invoice, ("Julia Musterfrau", PiiType.Person), ("Müllerstr.100", PiiType.Address)));
        var safeLetter = tokenizer.Replace(letter, Entities(letter,
            ("MUSTERFRAU", PiiType.Person), ("Max Mustermann", PiiType.Person), ("Müllerstr. 100", PiiType.Address)));

        Assert.Equal("Rechnung an Frau [PERSON_1], [ADDRESS_1]", safeInvoice);
        Assert.Equal("Sehr geehrte Frau [PERSON_1], wir haben [PERSON_2] beauftragt. [ADDRESS_1]", safeLetter);
    }

    [Fact]
    public void The_vault_has_one_entry_per_token_with_the_first_value()
    {
        var tokenizer = new Tokenizer();
        const string text = "Julia Musterfrau, Tel. 0221 123 45 67, Rückruf 0221/1234567";

        tokenizer.Replace(text, Entities(text,
            ("Julia Musterfrau", PiiType.Person), ("0221 123 45 67", PiiType.Phone), ("0221/1234567", PiiType.Phone)));

        Assert.Equal(
            [new VaultEntry("[PERSON_1]", PiiType.Person, "Julia Musterfrau"),
             new VaultEntry("[PHONE_1]", PiiType.Phone, "0221 123 45 67")],
            tokenizer.Entries);
    }
}
