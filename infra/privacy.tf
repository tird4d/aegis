# Module 3 · Privacy layer. Language PII runs on the existing Foundry resource (reading.tf), so no new AI resource.

# Markdown with tokens instead of PII: the only text later modules (and every LLM) may read (P.2, 3.11).
resource "azurerm_storage_container" "claims_safe" {
  name                  = "claims-safe"
  storage_account_id    = azurerm_storage_account.main.id
  container_access_type = "private"
}

# Metadata of module 3: one "file" document per file, one "form" document, the step (3.11).
resource "azurerm_cosmosdb_sql_container" "contexts" {
  name                = "contexts"
  resource_group_name = azurerm_resource_group.main.name
  account_name        = azurerm_cosmosdb_account.main.name
  database_name       = azurerm_cosmosdb_sql_database.main.name
  partition_key_paths = ["/claimId"]
}

# Token <-> real value, one document per claim (3.12). The most sensitive data of the system:
# only module 3 writes, only the letter rendering (module 7) reads.
resource "azurerm_cosmosdb_sql_container" "pii_vault" {
  name                = "pii-vault"
  resource_group_name = azurerm_resource_group.main.name
  account_name        = azurerm_cosmosdb_account.main.name
  database_name       = azurerm_cosmosdb_sql_database.main.name
  partition_key_paths = ["/claimId"]
}

# Queue that starts module 4 (agent). Written only by the Dispatcher (Q.6).
resource "azurerm_storage_queue" "claim_redacted" {
  name               = "claim-redacted"
  storage_account_id = azurerm_storage_account.main.id
}
