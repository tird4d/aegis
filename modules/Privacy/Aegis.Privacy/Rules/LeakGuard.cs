using Aegis.Privacy.Models;

namespace Aegis.Privacy.Rules;

// Thrown when a safe text still contains personal data. The message names only the types,
// never the values: exception messages end up in logs (Application Insights).
public class PiiLeakException(IEnumerable<PiiType> types)
    : Exception($"Safe text still contains personal data: {string.Join(", ", types.Distinct())}.");

// Fail closed (3.9): after replacing, search the safe text again with the two exact layers.
// If anything is found, the whole run stops and nothing is stored; the queue tries again.
public static class LeakGuard
{
    public static void Check(string safeText, IReadOnlyList<KnownValue> known)
    {
        var leaks = KnownEntities.Find(safeText, known)
            .Concat(RegexDetector.Find(safeText))
            .Select(e => e.Type)
            .ToList();

        if (leaks.Count > 0)
        {
            throw new PiiLeakException(leaks);
        }
    }
}
