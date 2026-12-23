namespace Aegis.Contracts.Readers;

// A SEPARATE window of module 3 for the most sensitive data: token → real value (3.12, 7.3).
// Only module 7 registers it, to render the final letter for a human, in C#, never for an LLM.
// It is not part of IRedactedResults on purpose: modules 4 and 5 cannot even ask for it.
public interface IPiiVaultReader
{
    // e.g. "[PERSON_1]" → "Julia Musterfrau". Empty if the claim has no vault.
    Task<IReadOnlyDictionary<string, string>> GetTokensAsync(Guid claimId);
}
