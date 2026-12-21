namespace Aegis.Reading.Ports;

// Port: reads one file and returns its text as markdown (2.1). Adapter: Content Understanding, prebuilt-layout.
public interface ILayoutAnalyzer
{
    // Throws UnreadableFileException for a permanent error (broken or protected file, 2.4).
    // Any other exception is temporary (429, 5xx): it goes up, and the queue tries again.
    Task<LayoutResult> AnalyzeAsync(Stream content, string contentType);
}

public record LayoutResult(string Markdown, int Pages);

// A permanent error for one file: retrying does not help, so the file gets Outcome = Unreadable.
public class UnreadableFileException(string reason) : Exception(reason);
