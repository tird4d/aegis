namespace Aegis.Privacy.Rules;

// A piece of a longer text; Offset = where it starts in the full text.
public record Chunk(int Offset, string Text);

// Azure AI Language accepts at most 5,120 characters per document. Longer texts are cut into chunks,
// at paragraph borders where possible (3.4). The Offset lets us move the positions found in a chunk
// back to positions in the full text.
public static class Chunker
{
    public const int MaxLength = 5000;

    public static IReadOnlyList<Chunk> Split(string text, int maxLength = MaxLength)
    {
        var chunks = new List<Chunk>();
        var start = 0;
        while (start < text.Length)
        {
            var end = Math.Min(start + maxLength, text.Length);
            if (end < text.Length)
            {
                // Cut after the last empty line inside the window. No empty line → hard cut
                // (known limitation: a name may be split; no overlap between chunks, 3.4).
                var paragraph = text.LastIndexOf("\n\n", end - 1, end - start, StringComparison.Ordinal);
                if (paragraph > start)
                {
                    end = paragraph + 2;
                }
            }

            chunks.Add(new Chunk(start, text[start..end]));
            start = end;
        }
        return chunks;
    }
}
