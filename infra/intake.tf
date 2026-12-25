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

# ---------- Function App (spec 08, T8.2) ----------

module "intake_app" {
  source = "./function-app"

  name                = "intake"
  prefix              = var.prefix
  suffix              = local.suffix
  resource_group_name = azurerm_resource_group.main.name
  location            = azurerm_resource_group.main.location
  tags                = local.tags

  host_storage_account_id       = azurerm_storage_account.host.id
  host_storage_account_name     = azurerm_storage_account.host.name
  host_blob_endpoint            = azurerm_storage_account.host.primary_blob_endpoint
  appinsights_connection_string = azurerm_application_insights.main.connection_string

  # Same names as in local.settings.json: only addresses, no keys.
  app_settings = {
    "BlobEndpoint"   = azurerm_storage_account.main.primary_blob_endpoint
    "CosmosEndpoint" = azurerm_cosmosdb_account.main.endpoint
  }
}

# ---------- Data roles of Intake (spec 08, T8.3): only its own data (D.2) ----------

# Write the original files, only in the container "claims".
resource "azurerm_role_assignment" "intake_blob" {
  scope                = azurerm_storage_container.claims.id
  role_definition_name = "Storage Blob Data Contributor"
  principal_id         = module.intake_app.principal_id
}

# Read and write documents, only in the Cosmos container "claims" (not the whole account).
resource "azurerm_cosmosdb_sql_role_assignment" "intake_data" {
  resource_group_name = azurerm_resource_group.main.name
  account_name        = azurerm_cosmosdb_account.main.name
  role_definition_id  = "${azurerm_cosmosdb_account.main.id}/sqlRoleDefinitions/00000000-0000-0000-0000-000000000002"
  principal_id        = module.intake_app.principal_id
  scope               = "${azurerm_cosmosdb_account.main.id}/dbs/${azurerm_cosmosdb_sql_database.main.name}/colls/${azurerm_cosmosdb_sql_container.claims.name}"
}
