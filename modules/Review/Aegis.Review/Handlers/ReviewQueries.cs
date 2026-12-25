using Aegis.Contracts.Readers;
using Aegis.Review.Models;
using Aegis.Review.Ports;
using Aegis.Review.Rules;

namespace Aegis.Review.Handlers;

// Read side of the review UI: everything the pages show, only through the windows (D.9) and own data.
public class ReviewQueries(
    IAgentResults agent,          // module 5
    IExtractionResults facts,     // module 4
    IClaimReader claims,          // module 1: one claim
    IClaimList claimList,         // module 1: all claims, for the queue
    IReadResults readResults,     // module 2: could each file be read?
    IPiiVaultReader vault,        // module 3: tokens → real values, only here (7.3)
    IDecisionStore decisions)     // own data
{
    // The work queue: the newest claims with their status. It starts from the claims, not from the agent runs,
    // so a claim that never reached the agent is visible too. The page filters and sorts.
    public async Task<IReadOnlyList<QueueItem>> GetQueueAsync(int max = 100)
    {
        var now = DateTimeOffset.UtcNow;
        var all = await claimList.ListAsync(max);
        var runs = (await agent.ListRunsAsync(max)).ToDictionary(r => r.ClaimId);
        var decided = (await decisions.ListAsync(runs.Keys.ToList())).ToDictionary(d => d.ClaimId);

        var rows = new List<QueueItem>();
        foreach (var claim in all)
        {
            if (runs.TryGetValue(claim.ClaimId, out var run))
                rows.Add(QueueRow.Checked(claim, run, decided.GetValueOrDefault(claim.ClaimId), now));
            else   // only for the few claims without a result: ask how far they came
                rows.Add(QueueRow.Unchecked(claim, await readResults.GetDocumentsAsync(claim.ClaimId),
                    await facts.GetFactsAsync(claim.ClaimId) is not null, now));
        }
        return rows;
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
