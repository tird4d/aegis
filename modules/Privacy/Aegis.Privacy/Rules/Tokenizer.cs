using System.Text;
using Aegis.Privacy.Models;

namespace Aegis.Privacy.Rules;

// One line of the pii-vault: [PERSON_1] = "Julia Musterfrau" (3.12).
public record VaultEntry(string Token, PiiType Type, string Value);

// Replaces entities with tokens. One Tokenizer per claim, so the same person gets the same token
// in every file and in the form (3.7). It is a class (not static) because it remembers the tokens.
public class Tokenizer
{
    private static readonly string[] Titles = ["herr", "frau", "dr"];

    private readonly List<VaultEntry> entries = [];

    // All tokens of this claim; the handler stores them in pii-vault.
    public IReadOnlyList<VaultEntry> Entries => entries;

    // entities must not overlap and must be sorted by position (EntityMerger does that).
    public string Replace(string text, IReadOnlyList<PiiEntity> entities)
    {
        var result = new StringBuilder();
        var position = 0;
        foreach (var e in entities)
        {
            result.Append(text, position, e.Start - position);   // the text before the entity
            result.Append(TokenFor(e));
            position = e.End;
        }
        result.Append(text, position, text.Length - position);   // the rest after the last entity
        return result.ToString();
    }

    private string TokenFor(PiiEntity entity)
    {
        var key = Normalize(entity.Type, entity.Text);
        var existing = entries.FirstOrDefault(v => v.Type == entity.Type && SameValue(entity.Type, Normalize(v.Type, v.Value), key));
        if (existing is not null)
        {
            return existing.Token;
        }

        // Numbered per type: [PERSON_1], [PERSON_2], [EMAIL_1] ...
        var number = entries.Count(v => v.Type == entity.Type) + 1;
        var token = $"[{entity.Type.ToString().ToUpperInvariant()}_{number}]";
        entries.Add(new VaultEntry(token, entity.Type, entity.Text));
        return token;
    }

    // "Frau Julia Musterfrau" → "julia musterfrau"; "Müllerstr.100" → "müllerstr 100"; phone → digits only.
    private static string Normalize(PiiType type, string value)
    {
        if (type == PiiType.Phone)
        {
            return new string(value.Where(char.IsDigit).ToArray());
        }

        // Every character that is not a letter or digit becomes a space, then we split into words.
        var cleaned = new string(value.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : ' ').ToArray());
        var words = cleaned.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(w => !Titles.Contains(w));
        return string.Join(' ', words);
    }

    // Same value, or for people and addresses: one is a whole-word part of the other
    // ("musterfrau" is part of "julia musterfrau"). Known limitation: two people with the same
    // last name get the same token if only the last name is written (3.7).
    private static bool SameValue(PiiType type, string a, string b)
    {
        if (a == b)
        {
            return true;
        }
        if (type is PiiType.Person or PiiType.Address)
        {
            return $" {a} ".Contains($" {b} ") || $" {b} ".Contains($" {a} ");
        }
        return false;
    }
}
