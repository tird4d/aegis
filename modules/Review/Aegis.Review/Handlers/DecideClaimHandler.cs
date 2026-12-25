using Aegis.Contracts.Models;
using Aegis.Contracts.Readers;
using Aegis.Review.Models;
using Aegis.Review.Ports;
using Aegis.Review.Rules;

namespace Aegis.Review.Handlers;

public record DecideClaim(Guid ClaimId, HumanDecision Decision, string? Note, string Letter, string DecidedBy,
    decimal? Amount = null, IReadOnlyList<string>? CountedInvoices = null);   // only for Approve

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

        var approve = command.Decision == HumanDecision.Approve;
        if (approve && command.Amount is not > 0)
            return new(["AmountRequired"]);

        if (NoteRequired(run, command.Decision, command.Amount) && string.IsNullOrWhiteSpace(command.Note))
            return new(["NoteRequired"]);

        var claim = await claims.GetAsync(command.ClaimId);
        var now = DateTimeOffset.UtcNow;
        await decisions.SaveAsync(new ReviewDecision(command.ClaimId, command.Decision, command.Note, command.Letter,
            run.Recommendation.ToString(), Follows(command.Decision, run.Recommendation), command.DecidedBy, now,
            approve ? command.Amount : null, approve ? command.CountedInvoices : null));
        await decisions.SaveStepAsync(new ClaimStep("step", command.ClaimId, claim?.CorrelationId ?? Guid.Empty,
            StepStatus.Completed, Reason: command.Decision.ToString(), Attempts: 1, FinishedAt: now));
        return new([]);
    }

    // Another decision or another amount is fine, but the human says why: later we evaluate the agent with it.
    // Also used by the page, so the field is marked before the human clicks.
    public static bool NoteRequired(AgentRun run, HumanDecision decision, decimal? amount) =>
        Follows(decision, run.Recommendation) != true
        || (decision == HumanDecision.Approve && amount != ToolResults.Payout(run)?.Payout);

    // ReferToExpert means "a human must look": the agent recommended no decision, so there is nothing
    // to follow (7.5). Null keeps these claims out of the agreement rate.
    public static bool? Follows(HumanDecision decision, Recommendation recommendation) => recommendation switch
    {
        Recommendation.Approve => decision == HumanDecision.Approve,
        Recommendation.RequestDocuments => decision == HumanDecision.RequestDocuments,
        _ => null,
    };
}
