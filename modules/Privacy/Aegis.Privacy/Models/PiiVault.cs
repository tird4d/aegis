using Aegis.Privacy.Rules;

namespace Aegis.Privacy.Models;

// Token ↔ real value for one claim, in the Cosmos container "pii-vault" (3.12).
// The most sensitive document of the system; deleting it makes the whole claim anonymous.
public record PiiVault(Guid ClaimId, IReadOnlyList<VaultEntry> Entries, DateTimeOffset CreatedAt)
{
    public string Id => ClaimId.ToString();   // one document per claim
    public string Type => "vault";
}
