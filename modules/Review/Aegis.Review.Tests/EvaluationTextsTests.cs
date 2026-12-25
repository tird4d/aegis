using System.Text.Json;
using Aegis.Review.Rules;

namespace Aegis.Review.Tests;

public class EvaluationTextsTests
{
    [Theory]
    [InlineData("2026-12-10", "10.12.2026")]
    [InlineData("1284.50", "1.284,50 €")]
    [InlineData("(empty)", "leer")]
    [InlineData("missing: 18.12.2026", "fehlt: 18.12.2026")]
    [InlineData("RequestDocuments or ReferToExpert", "Unterlagen anfordern oder Fachlich prüfen")]
    [InlineData("9000.00, with warning", "9.000,00 €, mit Warnung")]
    public void Values_of_a_run_are_shown_in_German(string value, string expected) =>
        Assert.Equal(expected, EvaluationTexts.Value(value));

    [Fact]
    public void The_input_of_a_case_becomes_labels_and_text()
    {
        var input = JsonDocument.Parse("""{"peril":"Water","documents":[{"type":"Invoice","total":320,"item":null}]}""").RootElement;

        Assert.Equal([("Schadenart", "Wasserschaden"), ("Dokumente", "Art: Rechnung\nGesamtbetrag: 320,00 €")], EvaluationTexts.Input(input));
    }
}
