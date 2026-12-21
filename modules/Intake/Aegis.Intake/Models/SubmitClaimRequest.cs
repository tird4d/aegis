using Aegis.Contracts.Models;

namespace Aegis.Intake.Models;

// One uploaded file. OpenRead can be called more than once: we read the file three times
// (first bytes, hash, upload), and each call gives a fresh stream from the start.
// No ContentType: the client can send anything there; we take it from the checked file type (1.15).
public record UploadedFile(string FileName, long SizeBytes, Func<Stream> OpenRead);

public record SubmitClaimRequest(
    string? IdempotencyKey,
    string PolicyNumber,
    PerilType Peril,
    DateOnly? IncidentDate,
    string? Description,
    Claimant Claimant,
    IReadOnlyList<UploadedFile> Files);

// CorrelationId: the id of this processing run, for the logs (spec 03). Null when rejected.
public record SubmitClaimResult(Guid? ClaimId, Guid? CorrelationId, IReadOnlyList<string> Errors)
{
    public bool IsAccepted => Errors.Count == 0;
}