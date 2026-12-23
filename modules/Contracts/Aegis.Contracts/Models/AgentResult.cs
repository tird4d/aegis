using System.ComponentModel;

namespace Aegis.Contracts.Models;

// The three possible recommendations (5.1). The agent recommends; only a human decides (5.2).
public enum Recommendation
{
    Approve,           // covered, documents complete, no risk signals
    RequestDocuments,  // something is missing or needs a better copy
    ReferToExpert,     // not covered, unclear, or risk signals: a human expert must look
}

// What the model returns at the end (5.1), with a strict schema built from this record (4.10, T5.6).
public record AgentResult(
    [property: Description("Your recommendation for the human claims handler.")]
    Recommendation Recommendation,
    [property: Description("Reason codes copied from the tool results that support the recommendation, e.g. PerilCovered, MissingPoliceReport.")]
    IReadOnlyList<string> Reasons,
    [property: Description("Two or three sentences for the claims handler: what you checked and why you recommend this.")]
    string Summary,
    [property: Description("Letter to the customer in German. Use the placeholders exactly as given (e.g. [PERSON_1]); never invent names, amounts or dates.")]
    string LetterDraft);
