using Aegis.Contracts.Models;
using Aegis.Contracts.Readers;
using Aegis.Extraction.Models;
using Aegis.Extraction.Ports;

namespace Aegis.Extraction.Tests;

// Test "plugs" for the ports of module 4: everything in memory, no Azure, no tokens.

public class FakeRedactedResults : IRedactedResults
{
    public List<SafeFileRecord> Files { get; } = [];
    public Dictionary<string, string> Texts { get; } = [];
    public FormContext? Form { get; set; }

    public Task<IReadOnlyList<SafeFileRecord>> GetFilesAsync(Guid claimId) =>
        Task.FromResult<IReadOnlyList<SafeFileRecord>>(Files.Where(f => f.ClaimId == claimId).ToList());

    public Task<string> ReadSafeTextAsync(string safePath) => Task.FromResult(Texts[safePath]);

    public Task<FormContext?> GetFormAsync(Guid claimId) => Task.FromResult(Form);
}

public class FakeReadResults : IReadResults
{
    public List<DocumentRecord> Documents { get; } = [];

    public Task<IReadOnlyList<DocumentRecord>> GetDocumentsAsync(Guid claimId) =>
        Task.FromResult<IReadOnlyList<DocumentRecord>>(Documents.Where(d => d.ClaimId == claimId).ToList());

    public Task<string> ReadMarkdownAsync(string readPath) =>
        throw new InvalidOperationException("Module 4 must never read the raw markdown of module 2.");
}

// Plays the model: answers by the type that is asked for. Every request is recorded,
// so tests can check what an LLM would have seen.
public class FakeLlmClient : ILlmClient
{
    public List<LlmRequest> Requests { get; } = [];

    // Which type the "model" answers for a given input. Default: invoice.
    public Func<string, DocumentType> Classify { get; set; } = _ => DocumentType.Invoice;
    public InvoiceFacts Invoice { get; set; } = new(null, null, null, null);
    public ReceiptFacts Receipt { get; set; } = new(null, null, null);
    public PoliceReportFacts PoliceReport { get; set; } = new(null);

    public Task<LlmResult<T>> CompleteAsync<T>(LlmRequest request)
    {
        Requests.Add(request);
        object output = typeof(T) switch
        {
            var t when t == typeof(Classification) => new Classification(Classify(request.Input)),
            var t when t == typeof(InvoiceFacts) => Invoice,
            var t when t == typeof(ReceiptFacts) => Receipt,
            var t when t == typeof(PoliceReportFacts) => PoliceReport,
            _ => throw new NotSupportedException(typeof(T).Name),
        };
        return Task.FromResult(new LlmResult<T>((T)output, "fake-model", InputTokens: 100, OutputTokens: 10));
    }
}

public class FakeExtractionStore : IExtractionStore
{
    public Dictionary<string, FileExtraction> Files { get; } = [];
    public ClaimFacts? Facts { get; private set; }
    public ClaimStep? Step { get; set; }

    public Task<ClaimStep?> GetStepAsync(Guid claimId) => Task.FromResult(Step);

    public Task<IReadOnlyList<FileExtraction>> GetFilesAsync(Guid claimId) =>
        Task.FromResult<IReadOnlyList<FileExtraction>>(Files.Values.Where(f => f.ClaimId == claimId).ToList());

    public Task SaveFileAsync(FileExtraction file) { Files[file.Id] = file; return Task.CompletedTask; }
    public Task SaveFactsAsync(ClaimFacts facts) { Facts = facts; return Task.CompletedTask; }
    public Task SaveStepAsync(ClaimStep step) { Step = step; return Task.CompletedTask; }
}
