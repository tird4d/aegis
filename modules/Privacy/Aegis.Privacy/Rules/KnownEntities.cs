using System.Text.RegularExpressions;
using Aegis.Contracts.Models;
using Aegis.Privacy.Models;

namespace Aegis.Privacy.Rules;

// One value we know from the claim form, e.g. (Person, "Julia Musterfrau").
public record KnownValue(PiiType Type, string Value);

// Layer 1 of 3.1: the claim form tells us who the claimant is. We search exactly these values
// in every text. This is the most reliable layer, and the same search is used by LeakGuard later.
public static class KnownEntities
{
    // Separators that may appear inside a phone number: "0221 - 12 34 56" = "02211234 56".
    private const string PhoneSeparators = @"[ \-/()]*";

    public static IReadOnlyList<KnownValue> FromClaim(Claim claim)
    {
        var values = new List<KnownValue>();
        var c = claim.Claimant;

        Add(PiiType.Person, c.Name);
        // Letters often use only the last name ("Sehr geehrte Frau Musterfrau").
        var parts = c.Name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length > 1)
        {
            Add(PiiType.Person, parts[^1]);   // ^1 = last element, like parts[-1] in Python
        }
        Add(PiiType.Address, c.Street);
        Add(PiiType.Email, c.Email);
        Add(PiiType.Phone, c.Phone);
        Add(PiiType.Policy, claim.PolicyNumber);
        // Postal code and city are not PII here (3.8).

        return values;

        void Add(PiiType type, string? value)
        {
            // Very short values ("Li") would match everywhere; known limitation.
            if (value is { Length: >= 3 })
            {
                values.Add(new KnownValue(type, value.Trim()));
            }
        }
    }

    public static IReadOnlyList<PiiEntity> Find(string text, IReadOnlyList<KnownValue> known)
    {
        var found = new List<PiiEntity>();
        foreach (var value in known)
        {
            foreach (Match m in PatternFor(value).Matches(text))
            {
                found.Add(new PiiEntity(value.Type, m.Index, m.Length, m.Value, PiiSource.Known));
            }
        }
        return found;
    }

    // Builds a forgiving search pattern for one value:
    // - upper/lower case does not matter
    // - spaces are flexible: "Müllerstr. 100" also finds "Müllerstr.100" and a line break between the words
    // - phone numbers: only the digits count, any separators between them
    // - a person also with a final "s" (genitive)
    // - not inside a longer word: "Muster" does not match "Musterfrau"
    private static Regex PatternFor(KnownValue value)
    {
        string core;
        if (value.Type == PiiType.Phone)
        {
            var digits = value.Value.Where(char.IsDigit).Select(d => d.ToString());
            core = string.Join(PhoneSeparators, digits);
        }
        else
        {
            var words = value.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Regex.Escape);
            core = string.Join(@"\s*", words);
            if (value.Type == PiiType.Person)
            {
                core += "s?";   // German genitive: "Frau Beispiels Wohnung"
            }
        }

        // (?<!\w) = "no letter/digit before", (?!\w) = "no letter/digit after".
        return new Regex($@"(?<!\w){core}(?!\w)", RegexOptions.IgnoreCase);
    }
}
