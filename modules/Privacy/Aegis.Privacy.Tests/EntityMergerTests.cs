using Aegis.Privacy.Models;
using Aegis.Privacy.Rules;

namespace Aegis.Privacy.Tests;

public class EntityMergerTests
{
    private const string Text = "Bauunternehmung Muster GmbH, Inhaber Max Mustermann";

    private static PiiEntity At(string part, PiiType type, PiiSource source)
    {
        var start = Text.IndexOf(part, StringComparison.Ordinal);
        return new PiiEntity(type, start, part.Length, part, source);
    }

    [Fact]
    public void Finds_the_company_name_by_its_legal_form()
    {
        var keep = Assert.Single(RegexDetector.FindOrganizations(Text));

        Assert.Equal("Bauunternehmung Muster GmbH", Text[keep.Start..keep.End]);
    }

    [Fact]
    public void A_language_person_inside_a_company_name_is_kept()
    {
        var muster = At("Muster", PiiType.Person, PiiSource.Language);
        var max = At("Max Mustermann", PiiType.Person, PiiSource.Language);

        var merged = EntityMerger.Merge([muster, max], RegexDetector.FindOrganizations(Text));

        Assert.Equal([max], merged);
    }

    [Fact]
    public void A_known_person_is_replaced_even_inside_a_company_name()
    {
        var known = At("Muster", PiiType.Person, PiiSource.Known);

        var merged = EntityMerger.Merge([known], RegexDetector.FindOrganizations(Text));

        Assert.Equal([known], merged);
    }

    [Fact]
    public void Overlapping_findings_the_biggest_wins_and_the_result_is_sorted()
    {
        var full = At("Max Mustermann", PiiType.Person, PiiSource.Language);
        var last = At("Mustermann", PiiType.Person, PiiSource.Known);
        var company = At("Bauunternehmung", PiiType.Person, PiiSource.Language);

        var merged = EntityMerger.Merge([last, full, company], []);

        Assert.Equal([company, full], merged);
    }
}
