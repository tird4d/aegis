using Aegis.Contracts;

namespace Aegis.Intake;

// One uploaded file. OpenRead can be called more than once: we read the file three times
// (first bytes, hash, upload), and each call gives a fresh stream from the start.
public record UploadedFile(string FileName, string ContentType, long SizeBytes, Func<Stream> OpenRead);

public record SubmitClaimRequest(
    string? IdempotencyKey,
    string PolicyNumber,
    PerilType Peril,
    DateOnly? IncidentDate,
    string? Description,
    Claimant Claimant,
    IReadOnlyList<UploadedFile> Files);

public record SubmitClaimResult(Guid? ClaimId, IReadOnlyList<string> Errors)
{
    public bool IsAccepted => Errors.Count == 0;
}