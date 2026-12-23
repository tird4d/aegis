using Aegis.Agent.Models;
using Aegis.Agent.Ports;
using Aegis.Contracts.Models;
using Aegis.Contracts.Readers;
using Aegis.Tools.Models;
using Aegis.Tools.Ports;

namespace Aegis.Agent.Tests;

// Plays the model: calls the tools it is told to, then answers with a fixed result.
internal class FakeAgent(Recommendation answer, params string[] callTools) : IClaimAgent
{
    public AgentRequest? Request;
    public int Runs;

    public Task<AgentOutcome> RunAsync(AgentRequest request)
    {
        Request = request;
        Runs++;
        foreach (var name in callTools)
            request.Tools.Single(t => t.Name == name).Run();
        return Task.FromResult(new AgentOutcome(
            new AgentResult(answer, ["PerilCovered"], "summary", "Sehr geehrte(r) [CUSTOMER],"), "fake-model", 100, 20));
    }
}

internal class FakeStore : IAgentRunStore
{
    public ClaimStep? Step;
    public AgentRun? Run;
    public Task<ClaimStep?> GetStepAsync(Guid claimId) => Task.FromResult(Step);
    public Task SaveRunAsync(AgentRun run) { Run = run; return Task.CompletedTask; }
    public Task SaveStepAsync(ClaimStep step) { Step = step; return Task.CompletedTask; }
}

// All windows of the other modules in one fake, filled with the Cologne claim.
internal class FakeWorld : IExtractionResults, IRedactedResults, IReadResults, IClaimReader, IPolicySource
{
    public static readonly Guid ClaimId = Guid.NewGuid();
    public ClaimFacts Facts;
    public Policy? Policy = new("POL-1001", new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31),
        [PerilType.Water, PerilType.Fire], 500, 50000, []);
    public int SameFile;

    public FakeWorld(DateOnly invoiceDate)
    {
        var invoice = new FileExtraction("f1", ClaimId, "rechnung_mueller.pdf", DocumentType.Invoice,
            new InvoiceFacts(new Fact<string>("Bau GmbH", "Bau GmbH"), new Fact<DateOnly>(invoiceDate, "x"),
                new Fact<decimal>(4162.92m, "x"), null),
            null, null, [], "v", "m", 0, 0, DateTimeOffset.UtcNow);
        Facts = new ClaimFacts(ClaimId,
            new FormFacts(PerilType.Water, new DateOnly(2026, 12, 1), "51000", "Wasser bei [PERSON_1]"),
            [invoice], 4162.92m, 0, DateTimeOffset.UtcNow);
    }

    public Task<ClaimFacts?> GetFactsAsync(Guid claimId) => Task.FromResult<ClaimFacts?>(Facts);
    public Task<FormContext?> GetFormAsync(Guid claimId) => Task.FromResult<FormContext?>(
        new FormContext(claimId, "POL-1001", PerilType.Water, null, null, "51000", "Köln"));
    public Task<IReadOnlyList<SafeFileRecord>> GetFilesAsync(Guid claimId) => throw new NotImplementedException();
    public Task<string> ReadSafeTextAsync(string safePath) => throw new NotImplementedException();
    public Task<IReadOnlyList<DocumentRecord>> GetDocumentsAsync(Guid claimId) =>
        Task.FromResult<IReadOnlyList<DocumentRecord>>([]);
    public Task<string> ReadMarkdownAsync(string readPath) => throw new NotImplementedException();
    public Task<Claim?> GetAsync(Guid claimId) => Task.FromResult<Claim?>(new Claim(claimId, claimId, Guid.NewGuid(),
        "POL-1001", PerilType.Water, null, null, new Claimant("Max Müller", null, null, null, null, null),
        [new ClaimFile("f1", "rechnung_mueller.pdf", "application/pdf", 1, "abc", "p")], DateTimeOffset.UtcNow));
    public Task<int> CountOtherClaimsWithFileAsync(string sha256, Guid claimId) => Task.FromResult(SameFile);
    public Task<Policy?> GetAsync(string policyNumber) => Task.FromResult(Policy);
}
