using Aegis.Contracts.Models;
using Aegis.Reading.Rules;

namespace Aegis.Reading.Tests;

public class TextQualityTests
{
    [Fact]
    public void Photo_without_text_is_NoText()
    {
        // What Content Understanding returns for a photo: only an image link.
        Assert.Equal(ReadOutcome.NoText, TextQuality.Classify("![](figures/1.1)\n\n"));
    }

    [Fact]
    public void Very_short_text_is_LowQuality()
    {
        Assert.Equal(ReadOutcome.LowQuality, TextQuality.Classify("Rech nung 12"));
    }

    [Fact]
    public void Invoice_text_is_Ok()
    {
        var markdown = "# RECHNUNG\n<table><tr><td>Summe:</td><td>5.498,25 €</td></tr></table>\n" +
                       "Facharbeiterstunden für die Verspachtelung der Fassade, Kalkzementputz 25 kg.";
        Assert.Equal(ReadOutcome.Ok, TextQuality.Classify(markdown));
    }
}
