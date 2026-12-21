using System.Text.RegularExpressions;
using Aegis.Privacy.Models;

namespace Aegis.Privacy.Rules;

// Layer 2 of 3.1: personal data with a fixed format. Exact and free, but it knows no names.
public static class RegexDetector
{
    private static readonly Regex Email = new(@"[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}");

    // German numbers: +49 / 0049 / 0, then 6–14 more digits with optional spaces, "-", "/", "(", ")".
    // No line breaks inside, and no "." (so dates like 10.02.2018 never match).
    private static readonly Regex Phone = new(@"(?:\+49|\b0049|\b0)[ \-/()]*[1-9](?:[ \-/()]*\d){5,13}");

    // Country code, 2 check digits, then 11–30 letters/digits, in groups of 4 with optional spaces.
    // A match counts only if the checksum is right (see IsValidIban).
    private static readonly Regex Iban = new(@"\b[A-Z]{2}\d{2}(?: ?[A-Z0-9]){11,30}\b");

    // German VAT id: DE + 9 digits. We also accept 8, because the public sample invoice uses "DE12345678".
    private static readonly Regex TaxId = new(@"\bDE ?\d{8,9}\b");

    // Company names by their legal form (3.5, rule 4): one to four capitalised words before GmbH, AG, ...
    // Backup for Language, which sometimes misses a company. These ranges are kept, not replaced.
    private static readonly Regex Organization = new(
        @"\b(?:[A-ZÄÖÜ][\w&.\-]*\s+){1,4}(?:GmbH|AG|KG|OHG|UG|GbR|e\.K\.|mbH)(?!\w)");

    public static IReadOnlyList<KeepRange> FindOrganizations(string text) =>
        Organization.Matches(text).Select(m => new KeepRange(m.Index, m.Index + m.Length)).ToList();

    public static IReadOnlyList<PiiEntity> Find(string text)
    {
        var found = new List<PiiEntity>();

        Add(Email, PiiType.Email);
        Add(Phone, PiiType.Phone);
        Add(TaxId, PiiType.TaxId);
        foreach (Match m in Iban.Matches(text))
        {
            if (IsValidIban(m.Value))
            {
                found.Add(new PiiEntity(PiiType.Iban, m.Index, m.Length, m.Value, PiiSource.Regex));
            }
        }

        // Matches may overlap (e.g. digits of an IBAN look like a phone number); EntityMerger decides later.
        return found;

        // Local function: it can use "text" and "found" from the method above.
        void Add(Regex regex, PiiType type)
        {
            foreach (Match m in regex.Matches(text))
            {
                found.Add(new PiiEntity(type, m.Index, m.Length, m.Value, PiiSource.Regex));
            }
        }
    }

    // ISO 13616 checksum: move the first 4 characters to the end, replace letters by numbers
    // (A = 10 … Z = 35), and the whole number mod 97 must be 1. Filters out random letter/digit strings.
    public static bool IsValidIban(string value)
    {
        var iban = value.Replace(" ", "");
        var rearranged = iban[4..] + iban[..4];

        var remainder = 0;
        foreach (var c in rearranged)
        {
            // Digits stay, letters become two digits. We compute mod 97 step by step,
            // because the full number has ~30 digits and does not fit into a long.
            var part = char.IsDigit(c) ? (c - '0').ToString() : (c - 'A' + 10).ToString();
            foreach (var digit in part)
            {
                remainder = (remainder * 10 + (digit - '0')) % 97;
            }
        }
        return remainder == 1;
    }
}
