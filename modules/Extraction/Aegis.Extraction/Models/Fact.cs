namespace Aegis.Extraction.Models;

// One extracted value with its evidence (4.9): the exact words in the document it comes from.
// The whole Fact is null when the document does not contain the value (4.1: no guessing).
// Grounding (4.11) checks in C# that Quote really is in the safe text.
public record Fact<T>(T Value, string Quote);
