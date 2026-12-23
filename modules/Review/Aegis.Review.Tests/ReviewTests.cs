using Aegis.Contracts.Models;
using Aegis.Contracts.Readers;
using Aegis.Review.Handlers;
using Aegis.Review.Models;
using Aegis.Review.Ports;
using Aegis.Review.Rules;

namespace Aegis.Review.Tests;

// All windows + the own store in one fake.
internal class FakeWorld : IAgentResults, IClaimReader, IExtractionResults, IPiiVaultReader, IDecisionStore
{
    public readonly List<AgentRun> Runs = [];
    public readonly Dictionary<Guid, ReviewDecision> Decisions = [];
    public ClaimStep? Step;

    public AgentRun AddRun(Recommendation recommendation, DateTimeOffset ranAt, params string[] risks)
    {
        var id = Guid.NewGuid();
        var risk = new ToolCall("CheckRiskSignals", new ToolResult("CheckRiskSignals",
            risks.Length > 0 ? "Signals" : "NoSignals", risks, new Dictionary<string, object?>()));
        var run = new AgentRun(id, recommendation, recommendation, [], "summary", "Sehr geehrte(r) [CUSTOMER], [PERSON_1]",
            [risk], [], new AgentInput(PerilType.Water, null, null, null, []), "agent@x", "m", 0, 0, ranAt);
        Runs.Add(run);
        return run;
    }

    public Task<AgentRun?> GetRunAsync(Guid claimId) => Task.FromResult(Runs.FirstOrDefault(r => r.ClaimId == claimId));
    public Task<IReadOnlyList<AgentRun>> ListRunsAsync(int max) => Task.FromResult<IReadOnlyList<AgentRun>>(Runs.Take(max).ToList());
    public Task<Claim?> GetAsync(Guid claimId) => Task.FromResult<Claim?>(new Claim(claimId, claimId, Guid.NewGuid(), "POL-1001",
        PerilType.Water, null, null, new Claimant("Julia Musterfrau", null, null, null, null, null), [], DateTimeOffset.UtcNow));
    public Task<int> CountOtherClaimsWithFileAsync(string sha256, Guid claimId) => Task.FromResult(0);
    public Task<ClaimFacts?> GetFactsAsync(Guid claimId) => Task.FromResult<ClaimFacts?>(null);
    public Task<IReadOnlyDictionary<string, string>> GetTokensAsync(Guid claimId) =>
        Task.FromResult<IReadOnlyDictionary<string, string>>(new Dictionary<string, string> { ["[PERSON_1]"] = "Max Handwerker" });
    Task<ReviewDecision?> IDecisionStore.GetAsync(Guid claimId) => Task.FromResult(Decisions.GetValueOrDefault(claimId));
    public Task<IReadOnlyList<ReviewDecision>> ListAsync(IReadOnlyList<Guid> claimIds) =>
        Task.FromResult<IReadOnlyList<ReviewDecision>>(Decisions.Values.Where(d => claimIds.Contains(d.ClaimId)).ToList());
    public Task SaveAsync(ReviewDecision decision) { Decisions[decision.ClaimId] = decision; return Task.CompletedTask; }
    public Task SaveStepAsync(ClaimStep step) { Step = step; return Task.CompletedTask; }
}

public class LetterRendererTests
{
    [Fact]
    public void Replaces_customer_and_tokens_with_real_values()
    {
        var text = LetterRenderer.Render("Sehr geehrte(r) [CUSTOMER], Ihr Handwerker [PERSON_1] …",
            new Dictionary<string, string> { ["[PERSON_1]"] = "Max Handwerker" }, "Julia Musterfrau");

        Assert.Equal("Sehr geehrte(r) Julia Musterfrau, Ihr Handwerker Max Handwerker …", text);
    }

    [Fact]
    public void Finds_tokens_that_have_no_value()
    {
        Assert.Equal(["[PERSON_9]"], LetterRenderer.UnresolvedTokens("Hallo Julia, [PERSON_9] hat …"));
    }
}

public class DecideClaimHandlerTests
{
    private static DecideClaim Command(Guid id, HumanDecision decision, string? note = null) =>
        new(id, decision, note, "Brief", "tester");

    [Fact]
    public async Task Saves_the_decision_and_the_step()
    {
        var world = new FakeWorld();
        var run = world.AddRun(Recommendation.Approve, DateTimeOffset.UtcNow);

        var result = await new DecideClaimHandler(world, world, world).HandleAsync(Command(run.ClaimId, HumanDecision.Approve));

        Assert.True(result.IsSaved);
        Assert.True(world.Decisions[run.ClaimId].FollowedAgent);
        Assert.Equal(StepStatus.Completed, world.Step!.Status);
    }

    [Fact]
    public async Task Not_following_the_agent_needs_a_note()
    {
        var world = new FakeWorld();
        var run = world.AddRun(Recommendation.Approve, DateTimeOffset.UtcNow);
        var handler = new DecideClaimHandler(world, world, world);

        Assert.Equal(["NoteRequiredWhenNotFollowingAgent"], (await handler.HandleAsync(Command(run.ClaimId, HumanDecision.Reject))).Errors);
        Assert.True((await handler.HandleAsync(Command(run.ClaimId, HumanDecision.Reject, "Rechnung gefälscht"))).IsSaved);
        Assert.False(world.Decisions[run.ClaimId].FollowedAgent);
    }

    [Fact]
    public void An_expert_decision_always_follows_refer_to_expert()
    {
        Assert.True(DecideClaimHandler.Follows(HumanDecision.Reject, Recommendation.ReferToExpert));
        Assert.True(DecideClaimHandler.Follows(HumanDecision.Approve, Recommendation.ReferToExpert));
    }

    [Fact]
    public async Task A_decision_is_final()
    {
        var world = new FakeWorld();
        var run = world.AddRun(Recommendation.ReferToExpert, DateTimeOffset.UtcNow);
        var handler = new DecideClaimHandler(world, world, world);
        await handler.HandleAsync(Command(run.ClaimId, HumanDecision.Approve));

        Assert.Equal(["AlreadyDecided"], (await handler.HandleAsync(Command(run.ClaimId, HumanDecision.Reject))).Errors);
    }

    [Fact]
    public async Task No_decision_before_the_agent_is_done()
    {
        var world = new FakeWorld();
        Assert.Equal(["AgentNotFinished"], (await new DecideClaimHandler(world, world, world)
            .HandleAsync(Command(Guid.NewGuid(), HumanDecision.Approve))).Errors);
    }
}

public class ReviewQueriesTests
{
    [Fact]
    public async Task Queue_shows_open_claims_first_with_their_risk_signals()
    {
        var world = new FakeWorld();
        var old = world.AddRun(Recommendation.ReferToExpert, DateTimeOffset.UtcNow.AddHours(-2), "SameFileInOtherClaim");
        var decided = world.AddRun(Recommendation.Approve, DateTimeOffset.UtcNow);
        await world.SaveAsync(new ReviewDecision(decided.ClaimId, HumanDecision.Approve, null, "", "Approve", true, "t", DateTimeOffset.UtcNow));

        var queue = await new ReviewQueries(world, world, world, world, world).GetQueueAsync();

        Assert.Equal([old.ClaimId, decided.ClaimId], queue.Select(q => q.ClaimId));
        Assert.Equal(["SameFileInOtherClaim"], queue[0].RiskSignals);
        Assert.Equal(HumanDecision.Approve, queue[1].Decision);
    }

    [Fact]
    public async Task Letter_preview_uses_the_vault_and_the_customer_name()
    {
        var world = new FakeWorld();
        var run = world.AddRun(Recommendation.Approve, DateTimeOffset.UtcNow);
        var queries = new ReviewQueries(world, world, world, world, world);

        var review = (await queries.GetClaimAsync(run.ClaimId))!;

        Assert.Equal("Sehr geehrte(r) Julia Musterfrau, Max Handwerker", await queries.RenderLetterAsync(review, run.LetterDraft));
    }
}
