using Aegis.Contracts.Models;

namespace Aegis.Tools.Models;

// Everything the tools may look at for ONE claim, loaded once by the agent before the model runs
// (spec 06, decision B). Tools are pure functions over this: same input, same answer, easy to test.
// No PII: facts are tokenized, the policy has no holder, other claims are only a number.
public record ClaimContext(
    Guid ClaimId,
    ClaimFacts Facts,                          // module 4
    string PolicyNumber,                       // from the safe form (module 3)
    Policy? Policy,                            // IPolicySource; null if not found
    IReadOnlyList<DocumentRecord> Documents,   // module 2: which files were LowQuality / Unreadable
    int OtherClaimsWithSameFile);              // module 1: risk signal "same file in another claim"
