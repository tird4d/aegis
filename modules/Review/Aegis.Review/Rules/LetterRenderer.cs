using System.Text.RegularExpressions;

namespace Aegis.Review.Rules;

// Puts the real values into a letter with tokens (7.3): plain string replacement in C#, no LLM.
public static partial class LetterRenderer
{
    public const string CustomerToken = "[CUSTOMER]";

    public static string Render(string letter, IReadOnlyDictionary<string, string> vault, string customerName)
    {
        var result = letter.Replace(CustomerToken, customerName);
        foreach (var (token, value) in vault)
            result = result.Replace(token, value);
        return result;
    }

    // Tokens still in the text after rendering, e.g. one the model invented. The UI warns about them.
    public static IReadOnlyList<string> UnresolvedTokens(string text) =>
        TokenPattern().Matches(text).Select(m => m.Value).Distinct().ToList();

    [GeneratedRegex(@"\[[A-Z]+(_\d+)?\]")]
    private static partial Regex TokenPattern();
}
