using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Aegis.Evaluation.Models;

namespace Aegis.Evaluation.Rules;

// The comparisons all runners share. Every value becomes text first, so "1284.5" and 1284.50m are equal.
public static class Compare
{
    private const string Empty = "(empty)";
    private static readonly Regex Amount = new(@"\d{1,3}(?:\.\d{3})+,\d{2}|\d+,\d{2}");

    // One check per expected field. A field that is not in the case file is not checked; null means "must be empty".
    public static IReadOnlyList<Check> Fields(JsonElement expected, IReadOnlyDictionary<string, object?> actual) =>
        expected.EnumerateObject()
            .Where(field => actual.ContainsKey(field.Name))
            .Select(field => Equal(field.Name, FromJson(field.Value), actual[field.Name]))
            .ToList();

    public static Check Equal(string name, object? expected, object? actual, CheckLevel level = CheckLevel.Model) =>
        new(name, Text(expected), Text(actual), Text(expected) == Text(actual), level);

    public static Check OneOf(string name, IReadOnlyList<string> allowed, string actual, CheckLevel level = CheckLevel.Model) =>
        new(name, string.Join(" or ", allowed), actual, allowed.Contains(actual), level);

    // All words must be in the text. Spaces do not count: OCR may write "1.284,50€" or "1.284,50 €".
    public static Check AllIn(string name, IReadOnlyList<string> words, string text)
    {
        var missing = words.Where(w => !Squeeze(text).Contains(Squeeze(w))).ToList();
        return new(name, "all found", missing.Count == 0 ? "all found" : "missing: " + string.Join(", ", missing), missing.Count == 0);
    }

    // None of the words may be in the text.
    public static Check NoneIn(string name, IReadOnlyList<string> words, string text, CheckLevel level = CheckLevel.Model)
    {
        var found = words.Where(w => Squeeze(text).Contains(Squeeze(w))).ToList();
        return new(name, "none found", found.Count == 0 ? "none found" : "found: " + string.Join(", ", found), found.Count == 0, level);
    }

    // Every amount in the text (German format) must be one of the known numbers: the model may not invent money.
    public static Check KnownAmounts(string name, string text, IReadOnlyCollection<decimal> known)
    {
        var unknown = Amount.Matches(text).Select(m => m.Value).Distinct()
            .Where(a => !known.Contains(decimal.Parse(a, CultureInfo.GetCultureInfo("de-DE")))).ToList();
        return new(name, "only known amounts", unknown.Count == 0 ? "only known amounts" : "invented: " + string.Join(", ", unknown), unknown.Count == 0);
    }

    private static string Squeeze(string text) => Regex.Replace(text, @"\s+", "").ToLowerInvariant();

    private static object? FromJson(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.Null => null,
        JsonValueKind.Number => value.GetDecimal(),
        _ => value.ToString(),
    };

    private static string Text(object? value) => value switch
    {
        null => Empty,
        decimal d => d.ToString("0.00", CultureInfo.InvariantCulture),
        DateOnly d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        _ => value.ToString()!,
    };
}
