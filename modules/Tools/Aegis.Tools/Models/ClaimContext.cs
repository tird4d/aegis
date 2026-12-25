using Aegis.Contracts.Models;

namespace Aegis.Tools.Models;

// Everything the tools may look at for ONE claim, loaded once by the agent before the model runs
// (spec 06, decision B). Tools are pure functions over this: same input, same answer, easy to test.
// No PII: facts are tokenized, the policy has no holder, other claims are only numbers.
public record ClaimContext(
    Guid ClaimId,
    ClaimFacts Facts,                          // module 4
    string PolicyNumber,                       // from the safe form (module 3)
    Policy? Policy,                            // IPolicySource; null if not found
    IReadOnlyList<DocumentRecord> Documents,   // module 2: which files were LowQuality / Unreadable
    IReadOnlyDictionary<string, int> FilesInOtherClaims);   // module 1: file id → how many other claims have
                                                            // the same file; only files with at least one
