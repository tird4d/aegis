using Aegis.Contracts.Models;
using Aegis.Extraction.Models;
using Aegis.Extraction.Rules;

namespace Aegis.Extraction.Tests;

public class GroundingTests
{
    // How module 2 delivers a table (HTML inside markdown), after module 3.
    private const string Text = """
        Bauunternehmung Muster
        [PERSON_1]
        <tr>
        <td>Rechnungssumme / Restzahlung:</td>
        <td>4.162,92 €</td>
        </tr>
        """;

    // Found with a real claim (spec 10): the company name stood only in the page header, which module 2 writes as a comment.
    [Fact]
    public void A_quote_from_a_page_header_comment_is_found()
    {
        Assert.Equal("sanitär muster gmbh [address_1] rechnung",
            Grounding.Normalize("<!-- PageHeader: Sanitär Muster GmbH [ADDRESS_1] -->\n# Rechnung").Replace("pageheader: ", "").Replace("# ", ""));
    }

    [Fact]
    public void A_quote_across_table_cells_with_other_case_and_spaces_is_found()
    {
        var unverified = new List<string>();
        var facts = new InvoiceFacts(null, null, new Fact<decimal>(4162.92m, "rechnungssumme / restzahlung:   4.162,92 €"), null);

        var checkedFacts = Grounding.Check(facts, Text, unverified);

        Assert.Equal(4162.92m, checkedFacts.Total!.Value);
        Assert.Empty(unverified);
    }

    [Fact]
    public void A_value_whose_quote_is_not_in_the_text_becomes_null_and_unverified()
    {
        var unverified = new List<string>();
        // The model "invented" a vendor that is not in the document.
        var facts = new InvoiceFacts(new Fact<string>("Muster Bau AG", "Muster Bau AG"), null, null, null);

        var checkedFacts = Grounding.Check(facts, Text, unverified);

        Assert.Null(checkedFacts.Vendor);
        Assert.Equal(["vendor"], unverified);
    }

    [Fact]
    public void A_missing_value_is_fine_and_not_unverified()
    {
        var unverified = new List<string>();

        Grounding.Check(new PoliceReportFacts(null), Text, unverified);

        Assert.Empty(unverified);
    }

    [Fact]
    public void An_empty_quote_is_not_proof()
    {
        var unverified = new List<string>();

        var checkedFacts = Grounding.Check(new InvoiceFacts(new Fact<string>("Muster", "  "), null, null, null), Text, unverified);

        Assert.Null(checkedFacts.Vendor);
    }

    // Found by the evaluation (facts-08): right quote, wrong year.
    [Theory]
    [InlineData("Tatzeit: 10.12.2026 zwischen 19:00 und 21:30 Uhr", "2026-12-10", true)]
    [InlineData("Tatzeit: 10.12.2026 zwischen 19:00 und 21:30 Uhr", "1012-12-10", false)]
    [InlineData("am 10. Dezember 2026", "2026-12-10", true)]
    [InlineData("Köln, 18. Dez. 2026", "2026-12-18", true)]   // facts-11
    [InlineData("3. März 2026", "2026-03-03", true)]
    [InlineData("18. Nov. 2026", "2026-12-18", false)]
    [InlineData("10. 12. 26", "2026-12-10", true)]
    [InlineData("vom 11.12.2026", "2026-12-01", false)]
    public void A_date_must_be_the_one_in_its_quote(string quote, string date, bool kept)
    {
        var unverified = new List<string>();
        var facts = Grounding.Check(new PoliceReportFacts(new Fact<DateOnly>(DateOnly.Parse(date), quote)), quote, unverified);

        Assert.Equal(kept, facts.IncidentDate is not null);
        Assert.Equal(kept ? [] : ["incidentDate"], unverified);
    }

    [Theory]
    [InlineData("Gesamtbetrag 1.284,50 €", 1284.5, true)]
    [InlineData("Gesamt 1284,50 EUR", 1284.5, true)]
    [InlineData("Summe 1.200 €", 1200, true)]
    [InlineData("Abschlag -500,00 €", 500, true)]
    [InlineData("Gesamtbetrag 1.900,00 €", 900, false)]
    [InlineData("Netto 100,00 € USt 19,00 €", 119, false)]   // calculated by the model
    public void An_amount_must_be_the_one_in_its_quote(string quote, double amount, bool kept)
    {
        var facts = Grounding.Check(new ReceiptFacts(null, new Fact<decimal>((decimal)amount, quote), null), quote, []);

        Assert.Equal(kept, facts.Price is not null);
    }
}
