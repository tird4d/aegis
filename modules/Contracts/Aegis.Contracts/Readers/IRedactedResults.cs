using Aegis.Contracts.Models;

namespace Aegis.Contracts.Readers;

// The "window" of module 3 (D.9): other modules read the safe results only through this interface.
// It shows only tokenized data. The pii-vault (token → real value) is never reachable through it (3.12).
// Module 3 implements it in Aegis.Privacy.Client.
public interface IRedactedResults
{
    // The safe files of a claim (only files that had text). Empty if module 3 has not finished.
    Task<IReadOnlyList<SafeFileRecord>> GetFilesAsync(Guid claimId);

    // The safe markdown of one file; safePath comes from SafeFileRecord.SafePath.
    Task<string> ReadSafeTextAsync(string safePath);

    // The claim form without personal data, or null if module 3 has not finished.
    Task<FormContext?> GetFormAsync(Guid claimId);
}
