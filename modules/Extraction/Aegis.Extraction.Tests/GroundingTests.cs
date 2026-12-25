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
}
