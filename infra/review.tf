# Module 7 · Human review.

# The human's final decision (7.2), owner module 7: one "decision" document per claim
# (letter with tokens, followed the agent or not) and the step.
resource "azurerm_cosmosdb_sql_container" "decisions" {
  name                = "decisions"
  resource_group_name = azurerm_resource_group.main.name
  account_name        = azurerm_cosmosdb_account.main.name
  database_name       = azurerm_cosmosdb_sql_database.main.name
  partition_key_paths = ["/claimId"]
}
