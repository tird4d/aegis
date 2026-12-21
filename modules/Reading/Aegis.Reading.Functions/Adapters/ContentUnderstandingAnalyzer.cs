using System.Text.Json;
using Aegis.Reading.Ports;
using Azure;
using Azure.AI.ContentUnderstanding;

namespace Aegis.Reading.Functions.Adapters;

// Adapter: ILayoutAnalyzer with Azure Content Understanding, analyzer "prebuilt-layout" (2.1): OCR + layout, no LLM.
public class ContentUnderstandingAnalyzer(ContentUnderstandingClient client) : ILayoutAnalyzer
{
    public async Task<LayoutResult> AnalyzeAsync(Stream content, string contentType)
    {
        try
        {
            // Long-running operation: WaitUntil.Completed lets the SDK poll until the result is ready.
            // ProcessingLocation.Geography: the file is processed only inside the resource's geography (EU), never globally.
            var operation = await client.AnalyzeBinaryAsync(
                WaitUntil.Completed,
                "prebuilt-layout",
                await BinaryData.FromStreamAsync(content),
                contentType: contentType,
                processingLocation: ProcessingLocation.Geography);

            var document = operation.Value.Contents.OfType<DocumentContent>().First();
            var pages = document.EndPageNumber - document.StartPageNumber + 1;

            return new LayoutResult(document.Markdown ?? "", pages);
        }
        catch (RequestFailedException e) when (e.Status == 400)
        {
            // 400 = the file itself is the problem (broken, protected, not a real document): retrying does not help (2.4).
            // Other errors (401/403 permissions, 429 rate limit, 5xx) are not the file's fault: they go up, the queue retries.
            throw new UnreadableFileException(InnerMessage(e));
        }
    }

    // The useful reason is in the inner error, e.g. "Failed to extract page count from input document."
    private static string InnerMessage(RequestFailedException e)
    {
        try
        {
            using var json = JsonDocument.Parse(e.GetRawResponse()!.Content);
            return json.RootElement.GetProperty("error").GetProperty("innererror").GetProperty("message").GetString()!;
        }
        catch
        {
            return e.Message.Split('\n')[0];
        }
    }
}
