using Aegis.Privacy.Models;
using Aegis.Privacy.Rules;

namespace Aegis.Privacy.Tests;

public class LeakGuardTests
{
    private static readonly IReadOnlyList<KnownValue> Known =
        [new(PiiType.Person, "Julia Musterfrau"), new(PiiType.Person, "Musterfrau")];

    [Fact]
    public void A_clean_safe_text_passes()
    {
        LeakGuard.Check("Rechnung an Frau [PERSON_1], Tel. [PHONE_1], 51000 Köln, 4.162,92 €", Known);
    }

    [Fact]
    public void A_known_name_left_in_the_text_stops_the_run()
    {
        var error = Assert.Throws<PiiLeakException>(() => LeakGuard.Check("Rechnung an Frau Musterfrau", Known));

        Assert.Contains("Person", error.Message);
        Assert.DoesNotContain("Musterfrau", error.Message);   // never a value in a log
    }

    [Fact]
    public void An_email_left_in_the_text_stops_the_run()
    {
        Assert.Throws<PiiLeakException>(() => LeakGuard.Check("Kontakt: kontakt@muster.de", Known));
    }
}

public class ChunkerTests
{
    [Fact]
    public void A_short_text_is_one_chunk()
    {
        var chunk = Assert.Single(Chunker.Split("kurz"));

        Assert.Equal(new Chunk(0, "kurz"), chunk);
    }

    [Fact]
    public void A_long_text_is_cut_at_paragraph_borders_and_nothing_is_lost()
    {
        var text = "aaaa\n\nbbbb\n\ncccc";   // three paragraphs of 6, 6 and 4 characters

        var chunks = Chunker.Split(text, maxLength: 10);

        // "aaaa\n\nbbbb" would fit, but it would cut paragraph b → cut after a. The rest has exactly 10 characters.
        Assert.Equal([new Chunk(0, "aaaa\n\n"), new Chunk(6, "bbbb\n\ncccc")], chunks);
        Assert.Equal(text, string.Concat(chunks.Select(c => c.Text)));
    }

    [Fact]
    public void A_paragraph_longer_than_the_limit_is_cut_hard()
    {
        var chunks = Chunker.Split(new string('x', 25), maxLength: 10);

        Assert.Equal([0, 10, 20], chunks.Select(c => c.Offset));
    }
}
