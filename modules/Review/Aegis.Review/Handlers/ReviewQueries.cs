using Aegis.Contracts.Readers;
using Aegis.Review.Models;
using Aegis.Review.Ports;
using Aegis.Review.Rules;

namespace Aegis.Review.Handlers;

// Read side of the review UI: everything the pages show, only through the windows (D.9) and own data.
public class ReviewQueries(
    IAgentResults agent,          // module 5
    IExtractionResults facts,     // module 4
    IClaimReader claims,          // module 1: customer name
    IReadResults readResults,     // module 2: could each file be read?
    IPiiVaultReader vault,        // module 3: tokens → real values, only here (7.3)
    IDecisionStore decisions)     // own data
{
    // The work queue: open claims first, then the newest.
    public async Task<IReadOnlyList<QueueItem>> GetQueueAsync(int max = 100)
    {
        var runs = await agent.ListRunsAsync(max);
        var decided = (await decisions.ListAsync(runs.Select(r => r.ClaimId).ToList()))
            .ToDictionary(d => d.ClaimId, d => d.Decision);

        return runs
            .Select(r => new QueueItem(r.ClaimId, r.Input.Peril, r.Recommendation,
                r.ToolCalls.Where(c => c.Tool == "CheckRiskSignals").SelectMany(c => c.Result.Reasons).Distinct().ToList(),
                r.GuardrailViolations.Count > 0, r.RanAt,
                decided.TryGetValue(r.ClaimId, out var d) ? d : null))
            .OrderBy(i => i.Decision is not null)
            .ThenByDescending(i => i.RanAt)
            .ToList();
    }

    // Null if the agent has not finished this claim.
    public async Task<ClaimReview?> GetClaimAsync(Guid claimId)
    {
        var run = await agent.GetRunAsync(claimId);
        if (run is null)
            return null;
        var claim = await claims.GetAsync(claimId);
        var claimFacts = await facts.GetFactsAsync(claimId);
        var documents = DocumentList.Build(claim?.Files ?? [], await readResults.GetDocumentsAsync(claimId), claimFacts, run);
        return new ClaimReview(claimId, claim?.Claimant.Name ?? "", claim, run, claimFacts, documents,
            ToolResults.Payout(run), await decisions.GetAsync(claimId));
    }

    // The letter as the customer would read it: tokens replaced with real values.
    public async Task<string> RenderLetterAsync(ClaimReview review, string letterWithTokens) =>
        LetterRenderer.Render(letterWithTokens, await vault.GetTokensAsync(review.ClaimId), review.CustomerName);
}
