using Aegis.Contracts.Json;
using Aegis.Contracts.Messages;
using Aegis.Contracts.Models;
using Aegis.Evaluation.Models;
using Aegis.Evaluation.Ports;
using Aegis.Evaluation.Rules;
using Aegis.Privacy.Handlers;
using Aegis.Privacy.Ports;
using Aegis.Reading.Ports;
using Aegis.Reading.Rules;
using System.Text.Json;

namespace Aegis.Eval.Runners;

// Module 2: is the important text in the result of Content Understanding?
public class OcrRunner(ILayoutAnalyzer analyzer, string testdata) : IGroupRunner
{
    private record Input(string File);
    private record Expected(ReadOutcome Outcome, IReadOnlyList<string> Words);

    public string Group => "ocr";
    public int Repeat => 1;

    public async Task<Answer> RunAsync(EvalCase testCase)
    {
        var (input, expected) = (testCase.Input.Deserialize<Input>(AegisJson.Options)!, testCase.Expected.Deserialize<Expected>(AegisJson.Options)!);
        await using var file = File.OpenRead(Path.Combine(testdata, input.File));
        var layout = await analyzer.AnalyzeAsync(file, input.File.EndsWith(".pdf") ? "application/pdf" : "image/jpeg");
        return new Answer(
        [
            Compare.Equal("outcome", expected.Outcome, TextQuality.Classify(layout.Markdown)),
            Compare.AllIn("words", expected.Words, layout.Markdown),
        ]);
    }
}

// Module 3: is all personal data gone, and is everything else still there?
public class PrivacyRunner(IPiiDetector detector) : IGroupRunner
{
    private record Input(Claimant Claimant, string PolicyNumber, string Text);
    private record Expected(IReadOnlyList<string> Replaced, IReadOnlyList<string> Kept);

    public string Group => "privacy";
    public int Repeat => 1;

    public async Task<Answer> RunAsync(EvalCase testCase)
    {
        var (input, expected) = (testCase.Input.Deserialize<Input>(AegisJson.Options)!, testCase.Expected.Deserialize<Expected>(AegisJson.Options)!);
        var id = Guid.NewGuid();
        var world = new MemoryWorld([]) { Claim = MemoryWorld.NewClaim(id, input.PolicyNumber, PerilType.Water, null, null, input.Claimant) };
        world.AddRawText(id, "f1", input.Text);

        await new RedactClaimHandler(world, world, detector, world, world, world).HandleAsync(new ClaimRead(id, id, 1));

        var safe = world.Texts["safe/f1"];
        return new Answer([Compare.NoneIn("replaced", expected.Replaced, safe), Compare.AllIn("kept", expected.Kept, safe)]);
    }
}
