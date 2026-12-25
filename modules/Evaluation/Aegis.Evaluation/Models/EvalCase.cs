using System.Text.Json;

namespace Aegis.Evaluation.Models;

// One test case = one file in testdata/eval/<group>/<id>.json. A new case needs no code.
// Input and Expected look different in every group, so they stay JSON here; the runner of the group knows their shape.
public record EvalCase(
    string Id,             // e.g. "facts-02", also the file name
    string Group,          // ocr, privacy, facts, recommendation, attacks
    string Title,          // German, for the page
    string Why,            // what is difficult here, German too
    bool Holdout,          // true = never used to improve a prompt, only for the first and the last run (spec 11, C)
    JsonElement Input,
    JsonElement Expected,  // written by a human BEFORE the model runs (spec 11, E)
    string? Source = null); // where the text comes from, if it is not ours
