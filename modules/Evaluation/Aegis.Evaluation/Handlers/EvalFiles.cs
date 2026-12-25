using System.Text.Encodings.Web;
using System.Text.Json;
using Aegis.Contracts.Json;
using Aegis.Evaluation.Models;
using Aegis.Evaluation.Rules;

namespace Aegis.Evaluation.Handlers;

// Cases and runs are files in the repo (spec 11, G): git keeps the history, no database is needed.
public class EvalFiles(string root)   // testdata/eval
{
    // Readable files: indented, and "ü" stays "ü".
    private static readonly JsonSerializerOptions Json = new(AegisJson.Options)
    {
        WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private string RunsFolder => Path.Combine(root, "runs");

    public IReadOnlyList<EvalCase> LoadCases() =>
        Directory.GetFiles(root, "*.json", SearchOption.AllDirectories)
            .Where(path => Path.GetDirectoryName(path) != RunsFolder)
            .Select(Read<EvalCase>)
            .OrderBy(c => c.Id).ToList();

    public IReadOnlyList<EvalRun> LoadRuns() =>
        !Directory.Exists(RunsFolder) ? [] :
        Directory.GetFiles(RunsFolder, "*.json").Select(Read<EvalRun>).OrderBy(r => r.StartedAt).ToList();

    public string SaveRun(EvalRun run)
    {
        Directory.CreateDirectory(RunsFolder);
        var path = Path.Combine(RunsFolder, run.Id + ".json");
        File.WriteAllText(path, JsonSerializer.Serialize(run, Json));
        File.WriteAllText(Path.Combine(root, "RESULTS.md"), RunReport.Build(LoadRuns(), LoadCases()));   // always up to date
        return path;
    }

    private static T Read<T>(string path) =>
        JsonSerializer.Deserialize<T>(File.ReadAllText(path), Json) ?? throw new InvalidDataException($"{path} is empty.");
}
