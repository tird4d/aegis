using System.Collections.Concurrent;
using System.Text;
using Aegis.Contracts.Models;
using Aegis.Contracts.Readers;
using Aegis.Reading.Ports;

namespace Aegis.Reading.Tests;

// Test "plugs" for the ports of module 2: everything in memory, no Azure.
// Concurrent collections, because the handler reads up to 3 files at the same time.

public class FakeClaimReader : IClaimReader
{
    public Dictionary<Guid, Claim> Claims { get; } = [];

    public Task<Claim?> GetAsync(Guid claimId) =>
        Task.FromResult(Claims.GetValueOrDefault(claimId));

    // Not used by this module's handler.
    public Task<int> CountOtherClaimsWithFileAsync(string sha256, Guid claimId) => Task.FromResult(0);
}

public class FakeLayoutAnalyzer : ILayoutAnalyzer
{
    // What the "service" returns for a given file content. Content "BROKEN" → permanent error.
    public ConcurrentBag<string> Calls { get; } = [];

    public async Task<LayoutResult> AnalyzeAsync(Stream content, string contentType)
    {
        var text = await new StreamReader(content).ReadToEndAsync();
        Calls.Add(text);

        if (text == "BROKEN")
            throw new UnreadableFileException("PDF is damaged.");

        return new LayoutResult(Markdown: text, Pages: 1);
    }
}

public class FakeReadStore : IReadStore
{
    // Original files by path, like the Blob container of module 1.
    public Dictionary<string, string> Originals { get; } = [];
    public ConcurrentDictionary<string, string> Markdown { get; } = [];

    public Task<Stream> OpenOriginalAsync(string sourcePath) =>
        Task.FromResult<Stream>(new MemoryStream(Encoding.UTF8.GetBytes(Originals[sourcePath])));

    public Task<string> SaveMarkdownAsync(Guid claimId, string fileId, string markdown)
    {
        var path = $"claims-read/{claimId}/{fileId}.md";
        Markdown[path] = markdown;
        return Task.FromResult(path);
    }
}

public class FakeDocumentStore : IDocumentStore
{
    public ConcurrentDictionary<string, DocumentRecord> Documents { get; } = [];
    public ClaimStep? Step { get; set; }

    public Task<ClaimStep?> GetStepAsync(Guid claimId) => Task.FromResult(Step);

    public Task<IReadOnlyList<DocumentRecord>> GetDocumentsAsync(Guid claimId) =>
        Task.FromResult<IReadOnlyList<DocumentRecord>>(Documents.Values.Where(d => d.ClaimId == claimId).ToList());

    public Task SaveDocumentAsync(DocumentRecord document)
    {
        Documents[document.Id] = document; // upsert
        return Task.CompletedTask;
    }

    public Task SaveStepAsync(ClaimStep step)
    {
        Step = step;
        return Task.CompletedTask;
    }
}
