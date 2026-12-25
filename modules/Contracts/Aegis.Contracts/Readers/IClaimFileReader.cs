namespace Aegis.Contracts.Readers;

// One original file, ready to be sent to the browser. The caller disposes Content.
public record ClaimFileContent(Stream Content, string ContentType);

// A SEPARATE window of module 1 for the original files (raw personal data!). Only module 7 registers it,
// to show a document to a human (spec 10, decision I). Not part of IClaimReader on purpose:
// the agent (module 5) reads claims too and must not be able to open an original.
public interface IClaimFileReader
{
    // Null if the claim does not exist or has no file with this id.
    Task<ClaimFileContent?> OpenAsync(Guid claimId, string fileId);
}
