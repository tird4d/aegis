using Aegis.Contracts.Models;
using Aegis.Privacy.Models;
using Aegis.Privacy.Rules;

namespace Aegis.Privacy.Tests;

public class KnownEntitiesTests
{
    // The claimant of the Cologne invoice, as she would fill in the claim form.
    private static readonly Claim Claim = new(
        Id: Guid.NewGuid(), ClaimId: Guid.NewGuid(), CorrelationId: Guid.NewGuid(),
        PolicyNumber: "HR-2018-004711", Peril: PerilType.Water, IncidentDate: null, Description: null,
        Claimant: new Claimant("Julia Musterfrau", "Müllerstr. 100", "51000", "Köln",
                               "julia.musterfrau@example.de", "0221 123 45 67"),
        Files: [], ReceivedAt: DateTimeOffset.UtcNow);

    private static readonly IReadOnlyList<KnownValue> Known = KnownEntities.FromClaim(Claim);

    [Fact]
    public void Takes_the_personal_fields_of_the_form_but_not_postal_code_and_city()
    {
        Assert.Contains(new KnownValue(PiiType.Person, "Julia Musterfrau"), Known);
        Assert.Contains(new KnownValue(PiiType.Person, "Musterfrau"), Known);
        Assert.Contains(new KnownValue(PiiType.Address, "Müllerstr. 100"), Known);
        Assert.Contains(new KnownValue(PiiType.Policy, "HR-2018-004711"), Known);
        Assert.DoesNotContain(Known, v => v.Value is "51000" or "Köln");
    }

    [Fact]
    public void Finds_the_claimant_in_an_image_alt_text_even_without_a_space()
    {
        // Real alt text of the Cologne invoice: "Müllerstr.100" has no space here.
        const string text = "![Bauvorhaben Müllerstr.100, / Lieferadresse Müllerstr. 100, 51000 Köln - Julia Musterfrau](figures/1.3)";

        var found = KnownEntities.Find(text, Known);

        Assert.Equal(2, found.Count(e => e.Type == PiiType.Address));
        Assert.Contains(found, e => e.Text == "Julia Musterfrau");
    }

    [Fact]
    public void Ignores_case_and_finds_the_last_name_alone()
    {
        var found = KnownEntities.Find("Sehr geehrte Frau MUSTERFRAU,", Known);

        Assert.Contains(found, e => e.Type == PiiType.Person && e.Text == "MUSTERFRAU");
    }

    // Found by the evaluation (privacy-12).
    [Fact]
    public void Finds_the_name_in_the_genitive()
    {
        var found = KnownEntities.Find("In Frau Musterfraus Wohnung", Known);

        Assert.Contains(found, e => e.Type == PiiType.Person && e.Text == "Musterfraus");
    }

    [Fact]
    public void Finds_a_phone_number_written_in_another_format()
    {
        var found = KnownEntities.Find("Rückruf unter 0221/1234567 erbeten", Known);

        Assert.Contains(found, e => e.Type == PiiType.Phone && e.Text == "0221/1234567");
    }

    [Fact]
    public void Does_not_match_inside_a_longer_word()
    {
        var found = KnownEntities.Find("Die Musterfrauen-Straße", Known);

        Assert.Empty(found);
    }
}
