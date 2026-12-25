using System.Collections.Concurrent;
using Aegis.Evaluation.Models;
using Aegis.Evaluation.Ports;

namespace Aegis.Evaluation.Handlers;

// Runs every case with the runner of its group, repeats it, and collects the results.
public class RunCasesHandler(IEnumerable<IGroupRunner> runners, TimeSpan retryDelay)
{
    // Few at the same time: the model deployment has a token limit per minute and is shared with the app.
    public const int MaxParallel = 2;

    private readonly Dictionary<string, IGroupRunner> runners = runners.ToDictionary(r => r.Group);

    public async Task<EvalRun> RunAsync(IReadOnlyList<EvalCase> cases, string change, string reason,
        IReadOnlyList<PromptText> prompts, Action<CaseResult>? progress = null)
    {
        var started = DateTimeOffset.UtcNow;
        var results = new ConcurrentBag<CaseResult>();   // several cases finish at the same time
        int input = 0, output = 0;

        await Parallel.ForEachAsync(cases, new ParallelOptions { MaxDegreeOfParallelism = MaxParallel }, async (testCase, _) =>
        {
            var runner = runners[testCase.Group];
            var attempts = new List<Attempt>();
            for (var i = 0; i < runner.Repeat; i++)
            {
                try
                {
                    var answer = await RunWithRetryAsync(runner, testCase);
                    attempts.Add(new Attempt(answer.Checks, Explanation: answer.Explanation));
                    Interlocked.Add(ref input, answer.InputTokens);
                    Interlocked.Add(ref output, answer.OutputTokens);
                }
                catch (Exception e)
                {
                    attempts.Add(new Attempt([], $"{e.GetType().Name}: {e.Message.Split('\n')[0]}"));
                }
            }
            var result = new CaseResult(testCase.Id, testCase.Group, testCase.Holdout, attempts);
            results.Add(result);
            progress?.Invoke(result);
        });

        return new EvalRun(started.ToString("yyyy-MM-dd-HHmmss"), started, change, reason, prompts,
            results.OrderBy(r => r.Id).ToList(), input, output);
    }

    // A second try only after a technical error (mostly 429: the limit counts per minute, so waiting helps).
    // A wrong answer is never repeated: that would make the result look better than it is.
    private async Task<Answer> RunWithRetryAsync(IGroupRunner runner, EvalCase testCase)
    {
        try
        {
            return await runner.RunAsync(testCase);
        }
        catch (Exception)
        {
            await Task.Delay(retryDelay);
            return await runner.RunAsync(testCase);
        }
    }
}
