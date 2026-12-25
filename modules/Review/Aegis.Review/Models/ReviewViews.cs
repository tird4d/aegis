using Aegis.Contracts.Models;

namespace Aegis.Review.Models;

// Everything the detail page shows for one claim (7.1, page 2). Built once per page load;
// every panel of the page reads from this record, so a new panel needs no new loading code.
public record ClaimReview(
    Guid ClaimId,
    string CustomerName,                   // real name: module 7 is for the human, behind a login (7.3)
    Claim? Claim,
    AgentRun Run,
    ClaimFacts? Facts,
    IReadOnlyList<ReviewDocument> Documents,   // every file, also the ones that could not be read
    PayoutBasis? Payout,                       // null = the agent calculated no payout
    ReviewDecision? Decision);
