namespace Aegis.Review.Models;

// What the human can decide (5.2: only a human makes the final decision).
public enum HumanDecision { Approve, Reject, RequestDocuments }

// One document per claim in the Cosmos container "decisions" (id = "decision", 7.2). Owner: module 7.
// The letter is stored WITH tokens: real names are put in only when it is shown or sent (7.3),
// so this container holds no more personal data than the rest of the safe zone.
public record ReviewDecision(
    Guid ClaimId,
    HumanDecision Decision,
    string? Note,                        // required when the human does not follow the agent
    string Letter,                       // final letter text, with tokens
    string AgentRecommendation,          // what the agent recommended, for later evaluation
    bool FollowedAgent,
    string DecidedBy,
    DateTimeOffset DecidedAt)
{
    public string Id => "decision";
    public string Type => "decision";
}
