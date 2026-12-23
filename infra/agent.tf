# Module 6 · Tools and module 5 · Agent.

# Insurance policies (6.5), owner module 6. Filled by tools/Aegis.Seed from testdata/policies.json.
resource "azurerm_cosmosdb_sql_container" "policies" {
  name                = "policies"
  resource_group_name = azurerm_resource_group.main.name
  account_name        = azurerm_cosmosdb_account.main.name
  database_name       = azurerm_cosmosdb_sql_database.main.name
  partition_key_paths = ["/policyNumber"]
}

# Agent results (5.4), owner module 5: one "run" document per claim (result, tool calls,
# guardrail, tokens) and the step. Read by the review UI (module 7).
resource "azurerm_cosmosdb_sql_container" "agent_runs" {
  name                = "agent-runs"
  resource_group_name = azurerm_resource_group.main.name
  account_name        = azurerm_cosmosdb_account.main.name
  database_name       = azurerm_cosmosdb_sql_database.main.name
  partition_key_paths = ["/claimId"]
}
