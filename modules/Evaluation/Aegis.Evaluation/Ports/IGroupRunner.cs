using Aegis.Evaluation.Models;

namespace Aegis.Evaluation.Ports;

// Port: runs one case of one group through the REAL handler of a module and compares the answer.
// Adapters: tools/Aegis.Eval/Runners. Tests: a fake.
public interface IGroupRunner
{
    string Group { get; }

    // How often a case is repeated. A language model can answer differently every time (3);
    // OCR and PII detection have a fixed model version and do not (1).
    int Repeat { get; }

    Task<Answer> RunAsync(EvalCase testCase);
}
