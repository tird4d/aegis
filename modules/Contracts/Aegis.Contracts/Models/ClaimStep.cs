using Aegis.Contracts.Tracing;

namespace Aegis.Contracts.Models;

public enum StepStatus { Completed, NeedsAttention }

// "Module N is done for this claim" (D.7). Each module keeps one in its own container.
// The Dispatcher watches these documents and sends the message for the next module (Q.6).
public record ClaimStep(
    string Id,                // always "step" (one per claim and module)
    Guid ClaimId,
    Guid CorrelationId,       // copied from the message the module received (D.6); the Dispatcher passes it on
    StepStatus Status,
    string? Reason,
    int Attempts,
    DateTimeOffset FinishedAt)
{
    // Every stored document says what it is (spec 03, I.12).
    public string Type => "step";

    // The trace this step was written in (I.14). Filled by itself when the step is created;
    // the Dispatcher continues it, so the next module joins the same trace.
    public string? TraceParent { get; init; } = ClaimTrace.Current;
} 