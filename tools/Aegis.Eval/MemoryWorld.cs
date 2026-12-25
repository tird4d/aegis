using Aegis.Agent.Ports;
using Aegis.Contracts.Models;
using Aegis.Contracts.Readers;
using Aegis.Extraction.Ports;
using Aegis.Privacy.Models;
using Aegis.Privacy.Ports;
using Aegis.Tools.Models;
using Aegis.Tools.Ports;

namespace Aegis.Eval;

// Cosmos and Blob for ONE try of ONE case, in memory. It implements the ports and windows the handlers need,
// so the handlers run unchanged. Every try gets a new world: nothing is left over from the try before.
public class MemoryWorld(IReadOnlyList<Policy> policies) :
    IClaimReader, IReadResults, IRedactedResults, IExtractionResults, IPolicySource,        // reading
    IExtractionStore, IAgentRunStore, ISafeStore, IContextStore, IVaultStore                // writing
{
    public Claim? Claim { get; set; }
    public FormContext? Form { get; set; }
    public ClaimFacts? Facts { get; set; }
    public AgentRun? Run { get; private set; }
    public List<DocumentRecord> Documents { get; } = [];
    public List<SafeFileRecord> SafeFiles { get; } = [];
    public List<FileExtraction> Extractions { get; } = [];
    public Dictionary<string, string> Texts { get; } = [];   // path → text, like Blob

    // ---- windows of the modules
    public Task<Claim?> GetAsync(Guid claimId) => Task.FromResult(Claim);
    public Task<int> CountOtherClaimsWithFileAsync(string sha256, Guid claimId) => Task.FromResult(0);
    public Task<IReadOnlyList<DocumentRecord>> GetDocumentsAsync(Guid claimId) => Task.FromResult<IReadOnlyList<DocumentRecord>>(Documents);
    public Task<string> ReadMarkdownAsync(string readPath) => Task.FromResult(Texts[readPath]);
    public Task<string> ReadSafeTextAsync(string safePath) => Task.FromResult(Texts[safePath]);
    public Task<FormContext?> GetFormAsync(Guid claimId) => Task.FromResult(Form);
    public Task<ClaimFacts?> GetFactsAsync(Guid claimId) => Task.FromResult(Facts);
    public Task<Policy?> GetAsync(string policyNumber) => Task.FromResult(policies.FirstOrDefault(p => p.PolicyNumber == policyNumber));
    Task<IReadOnlyList<SafeFileRecord>> IRedactedResults.GetFilesAsync(Guid claimId) => Task.FromResult<IReadOnlyList<SafeFileRecord>>(SafeFiles);
    Task<IReadOnlyList<FileExtraction>> IExtractionStore.GetFilesAsync(Guid claimId) => Task.FromResult<IReadOnlyList<FileExtraction>>(Extractions.ToList());

    // ---- stores of the modules
    public Task<ClaimStep?> GetStepAsync(Guid claimId) => Task.FromResult<ClaimStep?>(null);   // never "already done"
    public Task SaveStepAsync(ClaimStep step) => Task.CompletedTask;
    public Task SaveFileAsync(FileExtraction file) { Extractions.Add(file); return Task.CompletedTask; }
    public Task SaveFactsAsync(ClaimFacts facts) { Facts = facts; return Task.CompletedTask; }
    public Task SaveRunAsync(AgentRun run) { Run = run; return Task.CompletedTask; }
    public Task SaveFileAsync(SafeFileRecord file) { SafeFiles.Add(file); return Task.CompletedTask; }
    public Task SaveFormAsync(FormContext form) { Form = form; return Task.CompletedTask; }
    public Task SaveAsync(PiiVault vault) => Task.CompletedTask;
    public Task<string> SaveAsync(Guid claimId, string fileId, string safeMarkdown)
    {
        Texts[$"safe/{fileId}"] = safeMarkdown;
        return Task.FromResult($"safe/{fileId}");
    }

    // ---- building a case
    public void AddRawText(Guid claimId, string id, string text)
    {
        Texts[$"read/{id}"] = text;
        Documents.Add(new DocumentRecord(id, claimId, $"{id}.pdf", "", $"read/{id}", 1, ReadOutcome.Ok, null, DateTimeOffset.UtcNow));
    }

    public void AddSafeText(Guid claimId, string id, string text)
    {
        Texts[$"safe/{id}"] = text;
        SafeFiles.Add(new SafeFileRecord(id, claimId, $"{id}.pdf", $"safe/{id}", [], "eval", DateTimeOffset.UtcNow));
        Documents.Add(new DocumentRecord(id, claimId, $"{id}.pdf", "", null, 1, ReadOutcome.Ok, null, DateTimeOffset.UtcNow));
    }

    public static Claim NewClaim(Guid id, string policyNumber, PerilType peril, DateOnly? date, string? description, Claimant claimant) =>
        new(id, id, id, policyNumber, peril, date, description, claimant, [], DateTimeOffset.UtcNow);
}
