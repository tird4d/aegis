# Module 1 · Intake: original files in Blob, claims in Cosmos.

resource "azurerm_storage_container" "claims" {
  name                  = "claims"
  storage_account_id    = azurerm_storage_account.main.id
  container_access_type = "private"
}

# Module 1 · Intake. Partition key /claimId (D.4, D.8).
resource "azurerm_cosmosdb_sql_container" "claims" {
  name                = "claims"
  resource_group_name = azurerm_resource_group.main.name
  account_name        = azurerm_cosmosdb_account.main.name
  database_name       = azurerm_cosmosdb_sql_database.main.name
  partition_key_paths = ["/claimId"]
}
