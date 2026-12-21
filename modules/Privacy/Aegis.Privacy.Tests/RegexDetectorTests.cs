using Aegis.Privacy.Models;
using Aegis.Privacy.Rules;

namespace Aegis.Privacy.Tests;

public class RegexDetectorTests
{
    // A piece of the Cologne invoice, as Content Understanding returned it (spec 02).
    private const string CologneInvoice = """
        Tel. 0221 - 12 3456 78

        Fax 0221 - 98 7654 32
        kontakt@muster.de
        <td>Datum:</td><td>10.02.2018</td> <td>Kundennr.:</td><td>2001</td>
        <!-- PageFooter: Max Mustermann - Hauptstr. 100 - 50000 Köln - UID-Nummer: DE12345678 -->
        """;

    [Fact]
    public void Finds_email_phones_and_tax_id_in_the_cologne_invoice()
    {
        var found = RegexDetector.Find(CologneInvoice);

        Assert.Contains(found, e => e.Type == PiiType.Email && e.Text == "kontakt@muster.de");
        Assert.Contains(found, e => e.Type == PiiType.Phone && e.Text == "0221 - 12 3456 78");
        Assert.Contains(found, e => e.Type == PiiType.Phone && e.Text == "0221 - 98 7654 32");
        Assert.Contains(found, e => e.Type == PiiType.TaxId && e.Text == "DE12345678");
    }

    [Fact]
    public void Positions_point_to_the_found_text()
    {
        foreach (var e in RegexDetector.Find(CologneInvoice))
        {
            Assert.Equal(e.Text, CologneInvoice[e.Start..e.End]);
        }
    }

    [Fact]
    public void Dates_amounts_and_customer_numbers_are_not_pii()
    {
        var found = RegexDetector.Find("Datum: 10.02.2018, Summe: 5.498,25 €, Kundennr.: 2001, 50000 Köln");

        Assert.Empty(found);
    }

    [Fact]
    public void Finds_a_valid_iban_with_or_without_spaces()
    {
        // Standard example IBAN of a German bank (valid checksum).
        var found = RegexDetector.Find("IBAN: DE89 3704 0044 0532 0130 00 und DE89370400440532013000");

        Assert.Equal(2, found.Count(e => e.Type == PiiType.Iban));
    }

    [Fact]
    public void Ignores_an_iban_with_a_wrong_checksum()
    {
        Assert.False(RegexDetector.IsValidIban("DE88 3704 0044 0532 0130 00"));
        Assert.True(RegexDetector.IsValidIban("DE89 3704 0044 0532 0130 00"));
    }
}
