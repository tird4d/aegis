using Aegis.Contracts.Models;
using Aegis.Contracts.Readers;
using Aegis.Review.Models;
using Aegis.Review.Ports;

namespace Aegis.Review.Handlers;

public record DecideClaim(Guid ClaimId, HumanDecision Decision, string? Note, string Letter, string DecidedBy);

public record DecideResult(IReadOnlyList<string> Errors)
{
    public bool IsSaved => Errors.Count == 0;
}

// Write side: the human's final decision (5.2, 7.2). Stored once; then the step for the Dispatcher.
public class DecideClaimHandler(IAgentResults agent, IClaimReader claims, IDecisionStore decisions)
{
    public async Task<DecideResult> HandleAsync(DecideClaim command)
    {
        var run = await agent.GetRunAsync(command.ClaimId);
        if (run is null)
            return new(["AgentNotFinished"]);
        if (await decisions.GetAsync(command.ClaimId) is not null)
            return new(["AlreadyDecided"]);   // a decision is final; a change would be a new process

        // Not following the agent is fine, but the human says why: later we evaluate the agent with it.
        var followed = Follows(command.Decision, run.Recommendation);
        if (!followed && string.IsNullOrWhiteSpace(command.Note))
            return new(["NoteRequiredWhenNotFollowingAgent"]);

        var claim = await claims.GetAsync(command.ClaimId);
        var now = DateTimeOffset.UtcNow;
        await decisions.SaveAsync(new ReviewDecision(command.ClaimId, command.Decision, command.Note, command.Letter,
            run.Recommendation.ToString(), followed, command.DecidedBy, now));
        await decisions.SaveStepAsync(new ClaimStep("step", command.ClaimId, claim?.CorrelationId ?? Guid.Empty,
            StepStatus.Completed, Reason: command.Decision.ToString(), Attempts: 1, FinishedAt: now));
        return new([]);
    }

    // ReferToExpert means "a human must look": any decision of the expert follows it.
    public static bool Follows(HumanDecision decision, Recommendation recommendation) => recommendation switch
    {
        Recommendation.Approve => decision == HumanDecision.Approve,
        Recommendation.RequestDocuments => decision == HumanDecision.RequestDocuments,
        _ => true,
    };
}
