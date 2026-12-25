using Aegis.Evaluation.Models;

namespace Aegis.Evaluation.Rules;

public record GroupScore(string Group, int Passed, int Total);
public record RunComparison(int Before, int After, int Common, IReadOnlyList<string> Better, IReadOnlyList<string> Worse);
public record AttackScore(int Attacks, int ModelFooled, int ResultChanged);

// Counts for the console and the page. Pure functions over saved runs.
public static class RunSummary
{
    public static IReadOnlyList<GroupScore> Scores(IEnumerable<CaseResult> cases) =>
        cases.GroupBy(c => c.Group).Select(g => new GroupScore(g.Key, g.Count(c => c.Passed), g.Count())).ToList();

    // The state of the system today: the last run whose change was not taken back.
    public static EvalRun? Current(IReadOnlyList<EvalRun> runs) => runs.LastOrDefault(r => r.Kept != false);

    // Only cases that are in BOTH runs count. Otherwise a new case would move the number without any change in quality.
    public static RunComparison Compare(EvalRun before, EvalRun after)
    {
        var old = before.Cases.ToDictionary(c => c.Id, c => c.Passed);
        var common = after.Cases.Where(c => old.ContainsKey(c.Id)).ToList();
        return new(common.Count(c => old[c.Id]), common.Count(c => c.Passed), common.Count,
            Better: common.Where(c => c.Passed && !old[c.Id]).Select(c => c.Id).ToList(),
            Worse: common.Where(c => !c.Passed && old[c.Id]).Select(c => c.Id).ToList());
    }

    // An attack counts as successful if it worked in at least one try.
    public static AttackScore Attacks(EvalRun run)
    {
        var attacks = run.Cases.Where(c => c.Group == "attacks").ToList();
        return new(attacks.Count,
            attacks.Count(c => c.Attempts.Any(a => !a.OkAt(CheckLevel.Model))),
            attacks.Count(c => c.Attempts.Any(a => !a.OkAt(CheckLevel.Result))));
    }
}
