namespace Aegis.Contracts.Models;

public record Claim(
    Guid Id,                  // Cosmos needs a field "id"; for a claim it is the same as ClaimId
    Guid ClaimId,             // partition key (D.8)
    Guid CorrelationId,
    string PolicyNumber,
    PerilType Peril,
    DateOnly? IncidentDate,
    string? Description,
    Claimant Claimant,
    IReadOnlyList<ClaimFile> Files,
    DateTimeOffset ReceivedAt)
{
    // Every stored document says what it is (spec 03, I.12). Written to Cosmos, ignored when read.
    public string Type => "claim";
}

public record Claimant(
    string Name,
    string? Street,
    string? PostalCode,
    string? City,
    string? Email,
    string? Phone);

public record ClaimFile(
    string FileId,            // first 16 hex chars of SHA-256 (1.11)
    string FileName,
    string ContentType,
    long SizeBytes,
    string Sha256,
    string BlobPath);         // claims/{claimId}/{fileId}.pdf