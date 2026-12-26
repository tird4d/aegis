namespace Aegis.Contracts;

// The one place for the database name (I.28, found by @Tirdad). const, so it also works inside [CosmosDBTrigger(...)].
// Not a setting: every environment has its own Cosmos account, the database name is the same in all of them (D.1).
public static class CosmosNames
{
    public const string Database = "claimscopilot";
}
