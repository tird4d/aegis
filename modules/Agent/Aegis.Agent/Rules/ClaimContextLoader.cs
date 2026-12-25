using Aegis.Contracts.Readers;
using Aegis.Tools.Models;
using Aegis.Tools.Ports;

namespace Aegis.Agent.Rules;

// Loads everything the tools need for one claim, once, before the model runs (spec 06, decision B).
// Only through the windows of the other modules (D.9) and the policy source.
public class ClaimContextLoader(
    IExtractionResults extraction,   // module 4: facts
    IRedactedResults redacted,       // module 3: safe form → policy number
    IReadResults readResults,        // module 2: file quality
    IClaimReader claims,             // module 1: file hashes → same file in other claims
    IPolicySource policies)          // module 6: the policy
{
    public async Task<ClaimContext> LoadAsync(Guid claimId)
    {
        var facts = await extraction.GetFactsAsync(claimId)
            ?? throw new InvalidOperationException($"Facts of claim {claimId} not found.");
        var form = await redacted.GetFormAsync(claimId)
            ?? throw new InvalidOperationException($"Safe form of claim {claimId} not found.");
        var claim = await claims.GetAsync(claimId)
            ?? throw new InvalidOperationException($"Claim {claimId} not found.");

        var filesInOtherClaims = new Dictionary<string, int>();
        foreach (var file in claim.Files)
        {
            var count = await claims.CountOtherClaimsWithFileAsync(file.Sha256, claimId);
            if (count > 0)
                filesInOtherClaims[file.FileId] = count;
        }

        return new ClaimContext(claimId, facts, form.PolicyNumber,
            await policies.GetAsync(form.PolicyNumber),
            await readResults.GetDocumentsAsync(claimId),
            filesInOtherClaims);
    }
}
