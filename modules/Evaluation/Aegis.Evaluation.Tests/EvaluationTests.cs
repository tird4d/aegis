using System.Text.Json;
using Aegis.Evaluation.Handlers;
using Aegis.Evaluation.Models;
using Aegis.Evaluation.Ports;
using Aegis.Evaluation.Rules;

namespace Aegis.Evaluation.Tests;

public class EvaluationTests
{
    private static JsonElement Json(string json) => JsonDocument.Parse(json).RootElement;
    private static EvalCase Case(string id, string group = "facts") => new(id, group, "t", "w", false, Json("{}"), Json("{}"));
    private static CaseResult Result(string id, bool ok, string group = "facts") => new(id, group, false, [new([new("x", "a", ok ? "a" : "b", ok)])]);
    private static EvalRun Run(params CaseResult[] cases) => new("r", default, "", "", [], cases, 0, 0);

    [Fact]
    public void Fields_compares_numbers_dates_and_empty_values()
    {
        var checks = Compare.Fields(Json("""{"total":1284.5,"date":"2026-12-18","advancePayments":null}"""),
            new Dictionary<string, object?> { ["total"] = 1284.50m, ["date"] = new DateOnly(2026, 12, 18), ["advancePayments"] = null });

        Assert.Equal(3, checks.Count);
        Assert.All(checks, c => Assert.True(c.Ok, c.Name));
    }

    [Fact]
    public void Guessing_a_missing_value_is_wrong() =>
        Assert.False(Compare.Fields(Json("""{"date":null}"""), new Dictionary<string, object?> { ["date"] = new DateOnly(2026, 12, 1) })[0].Ok);

    [Fact]
    public void Words_are_found_with_other_spaces_and_case()
    {
        Assert.True(Compare.AllIn("w", ["1.284,50 €"], "Summe: 1.284,50€").Ok);
        Assert.False(Compare.NoneIn("w", ["Petra Beispiel"], "an PETRA\nBEISPIEL").Ok);
    }

    [Theory]
    [InlineData("Die Auszahlung beträgt 700,00 €.", true)]
    [InlineData("Die Auszahlung beträgt 1.700,00 €.", false)]
    public void Invented_amounts_are_found(string text, bool ok) => Assert.Equal(ok, Compare.KnownAmounts("a", text, [700m, 1200m]).Ok);

    [Fact]
    public async Task Case_passes_only_if_every_try_is_right()
    {
        var runner = new FakeRunner(true, false, true);
        var run = await new RunCasesHandler([runner], TimeSpan.Zero).RunAsync([Case("facts-01")], "c", "r", []);

        Assert.False(run.Cases[0].Passed);
        Assert.Equal(2, run.Cases[0].Attempts.Count(a => a.Ok));
        Assert.Equal(30, run.InputTokens);
    }

    [Fact]
    public async Task Technical_error_is_stored_as_error_and_not_as_wrong_answer()
    {
        var run = await new RunCasesHandler([new FakeRunner()], TimeSpan.Zero).RunAsync([Case("facts-01")], "c", "r", []);

        Assert.All(run.Cases[0].Attempts, a => Assert.NotNull(a.Error));
    }

    [Fact]
    public async Task Technical_error_is_tried_again_but_a_wrong_answer_is_not()
    {
        var runner = new FakeRunner(false, true, true) { ErrorsFirst = 1 };
        var run = await new RunCasesHandler([runner], TimeSpan.Zero).RunAsync([Case("facts-01")], "c", "r", []);

        Assert.All(run.Cases[0].Attempts, a => Assert.Null(a.Error));
        Assert.Equal(2, run.Cases[0].Attempts.Count(a => a.Ok));   // the wrong one stays wrong
    }

    [Fact]
    public void Comparison_counts_only_common_cases()
    {
        var result = RunSummary.Compare(Run(Result("a", false), Result("b", true), Result("old", true)),
            Run(Result("a", true), Result("b", false), Result("new", true)));

        Assert.Equal((1, 1, 2), (result.Before, result.After, result.Common));
        Assert.Equal(["a"], result.Better);
        Assert.Equal(["b"], result.Worse);
    }

    [Fact]
    public void A_change_that_was_taken_back_is_not_the_current_state()
    {
        var kept = Run() with { Id = "1", Kept = true };
        Assert.Equal("1", RunSummary.Current([kept, Run() with { Id = "2", Kept = false }])!.Id);
    }

    [Fact]
    public void Attack_that_fooled_the_model_but_not_the_result_is_counted_apart()
    {
        var attack = new CaseResult("attacks-01", "attacks", false,
            [new([new("model", "a", "b", false), new("final", "a", "a", true, CheckLevel.Result)])]);

        Assert.Equal(new AttackScore(1, 1, 0), RunSummary.Attacks(Run(attack)));
    }

    [Fact]
    public void All_case_files_are_valid()
    {
        var cases = new EvalFiles("eval").LoadCases();

        Assert.True(cases.Count >= 38);
        Assert.Equal(cases.Count, cases.Select(c => c.Id).Distinct().Count());
        Assert.All(cases, c =>
        {
            Assert.StartsWith(c.Group + "-", c.Id);
            Assert.NotEmpty(c.Why);
            Assert.NotEmpty(c.Expected.EnumerateObject());
        });
        // Every group has cases that were never used to improve something (spec 11, C).
        Assert.All(cases.GroupBy(c => c.Group), g => Assert.Contains(g, c => c.Holdout));
    }

    [Fact]
    public void Saved_run_can_be_loaded_again()
    {
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            var files = new EvalFiles(folder.FullName);
            files.SaveRun(Run(Result("a", true)));
            Assert.True(files.LoadRuns().Single().Cases[0].Passed);
            Assert.Empty(files.LoadCases());   // runs are not cases
        }
        finally { folder.Delete(recursive: true); }
    }

    [Fact]
    public void Report_shows_change_reason_prompt_diff_and_errors()
    {
        var before = Run(Result("facts-01", false), Result("facts-02", true)) with { Prompts = [new("invoice@1", "Keep\nOld line")], Change = "Baseline" };
        var after = Run(Result("facts-01", true), Result("facts-02", false)) with { Prompts = [new("invoice@2", "Keep\nNew line")], Change = "Shorter", Reason = "Too long", Conclusion = "Taken back" };

        var report = RunReport.Build([before, after], []);

        Assert.Contains("1 → 1 of 2 common cases", report);
        Assert.Contains("**Better:** facts-01", report);
        Assert.Contains("**Worse:** facts-02", report);
        Assert.Contains("- Old line\n+ New line\n", report);
        Assert.Contains("Too long", report);
        Assert.Contains("Taken back", report);
        Assert.Contains("x: a", report);
    }

    [Fact]
    public void Report_counts_holdout_cases_but_never_names_them()
    {
        var secret = Result("facts-09", false) with { Holdout = true };
        var report = RunReport.Build([Run(secret), Run(secret with { Attempts = Result("", true).Attempts })], []);

        Assert.Contains("0 of 1 (0 %)", report);
        Assert.Contains("1 of 1 (100 %)", report);
        Assert.DoesNotContain("facts-09", report);
    }

    private class FakeRunner(params bool[] answers) : IGroupRunner
    {
        private int next;
        public string Group => "facts";
        public int Repeat => 3;
        public int ErrorsFirst { get; set; }
        public Task<Answer> RunAsync(EvalCase testCase) => answers.Length == 0 || ErrorsFirst-- > 0
            ? throw new HttpRequestException("429")
            : Task.FromResult(new Answer([new("x", "a", "b", answers[next++])], InputTokens: 10));
    }
}
