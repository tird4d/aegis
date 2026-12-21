using System.Text.RegularExpressions;
using Aegis.Contracts.Models;

namespace Aegis.Reading.Rules;

// Decides NoText / LowQuality / Ok from the markdown of one file (2.3, 2.5).
public static class TextQuality
{
    // Fewer letters and digits than this → LowQuality (for example a blurry scan).
    public const int MinCharacters = 50;

    public static ReadOutcome Classify(string markdown)
    {
        var count = CountTextCharacters(markdown);
        if (count == 0) return ReadOutcome.NoText;
        if (count < MinCharacters) return ReadOutcome.LowQuality;
        return ReadOutcome.Ok;
    }

    // Only real text counts: image links ![..](..), HTML tags <..> and comments are removed first,
    // because a photo without text still gives markdown like "![](figures/1.1)".
    private static int CountTextCharacters(string markdown)
    {
        var text = Regex.Replace(markdown, @"!\[[^\]]*\]\([^)]*\)", " ");
        text = Regex.Replace(text, @"<!--.*?-->", " ", RegexOptions.Singleline);
        text = Regex.Replace(text, @"<[^>]+>", " ");
        return text.Count(char.IsLetterOrDigit);
    }
}
