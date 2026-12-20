# The developer (whoever runs terraform, logged in with `az login`) gets data access,
# so the Function running locally can use DefaultAzureCredential without any keys.
# Each Function App gets its own role assignments later (decision 8).

data "azurerm_client_config" "current" {}

resource "azurerm_role_assignment" "dev_blob" {
  scope                = azurerm_storage_account.main.id
  role_definition_name = "Storage Blob Data Contributor"
  principal_id         = data.azurerm_client_config.current.object_id
}

# Cosmos DB data-plane role. Built-in "Cosmos DB Built-in Data Contributor" has this fixed id.
resource "azurerm_cosmosdb_sql_role_assignment" "dev_data" {
  resource_group_name = azurerm_resource_group.main.name
  account_name        = azurerm_cosmosdb_account.main.name
  role_definition_id  = "${azurerm_cosmosdb_account.main.id}/sqlRoleDefinitions/00000000-0000-0000-0000-000000000002"
  principal_id        = data.azurerm_client_config.current.object_id
  scope               = azurerm_cosmosdb_account.main.id
}
