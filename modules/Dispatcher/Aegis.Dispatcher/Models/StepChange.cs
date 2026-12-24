using Aegis.Contracts.Models;

namespace Aegis.Dispatcher.Models;

// One changed document from the Change Feed, read with only the fields the Dispatcher needs.
// Not ClaimStep: there Type is computed and always says "step", even for a claim document.
// Here Type and Status really come from the JSON; Status is null for documents that are not steps.
public record StepChange(string Id, string? Type, Guid ClaimId, Guid CorrelationId, StepStatus? Status,
    string? TraceParent = null) // the trace the step was written in (I.14)
{
    public bool IsCompletedStep => Type == "step" && Status == StepStatus.Completed;
}
