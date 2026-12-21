namespace Aegis.Contracts.Models;

public enum StepStatus { Completed, NeedsAttention }

public record ClaimStep(
    string Id,                // always "step"
    Guid ClaimId,
    StepStatus Status,
    string? Reason,
    int Attempts,
    DateTimeOffset FinishedAt); 