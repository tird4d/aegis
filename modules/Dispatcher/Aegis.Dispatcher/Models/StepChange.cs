using Aegis.Contracts.Models;

namespace Aegis.Dispatcher.Models;

// One changed document from the Change Feed, read with only the fields the Dispatcher needs.
// Not ClaimStep: there Type is computed and always says "step", even for a claim document.
// Here Type and Status really come from the JSON; Status is null for documents that are not steps.
// Status is text, not the enum (I.29, found by @Tirdad): the Dispatcher reads documents of other modules, and one
// with an unknown status must be skipped. With the enum, reading it would fail forever and stop the Change Feed.
public record StepChange(string Id, string? Type, Guid ClaimId, Guid CorrelationId, string? Status,
    string? TraceParent = null) // the trace the step was written in (I.14)
{
    public bool IsCompletedStep => Type == "step" && Status == nameof(StepStatus.Completed);
}
