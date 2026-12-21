using Aegis.Privacy.Models;

namespace Aegis.Privacy.Rules;

// A part of the text that must stay as it is, e.g. a company name "Bauunternehmung Muster GmbH" (3.5).
public record KeepRange(int Start, int End);

// Brings the results of the three layers together (3.1, 3.5). Output: entities that do not overlap,
// sorted by position, ready for the Tokenizer.
public static class EntityMerger
{
    public static IReadOnlyList<PiiEntity> Merge(IEnumerable<PiiEntity> entities, IEnumerable<KeepRange> keep)
    {
        // Rule 3.5: a Language finding inside a company name is kept ("Muster" in "Muster GmbH").
        // Known values and regex matches are always replaced, even inside a company name.
        var candidates = entities
            .Where(e => e.Source != PiiSource.Language || !keep.Any(k => e.Start >= k.Start && e.End <= k.End))
            // Biggest first; same size → the more reliable layer first (Known, Regex, Language = enum order).
            .OrderByDescending(e => e.Length)
            .ThenBy(e => e.Source);

        // Greedy: take an entity only if it does not overlap one we already took (3.1: biggest wins).
        var chosen = new List<PiiEntity>();
        foreach (var e in candidates)
        {
            if (!chosen.Any(c => e.Start < c.End && c.Start < e.End))
            {
                chosen.Add(e);
            }
        }

        return chosen.OrderBy(e => e.Start).ToList();
    }
}
