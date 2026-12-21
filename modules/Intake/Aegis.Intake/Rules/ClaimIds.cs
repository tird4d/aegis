using System.Security.Cryptography;
using System.Text;

namespace Aegis.Intake.Rules;

public static class ClaimIds
{
    // Same key → same claimId (decision 1.13). Hash, so a client can't pick a claimId.
    public static Guid FromIdempotencyKey(string idempotencyKey)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(idempotencyKey));
        return new Guid(hash.AsSpan(0, 16));
    }
}