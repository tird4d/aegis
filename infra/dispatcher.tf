# Dispatcher (Q.6): reads the Change Feed of every module container and sends the message for the next module.

# Bookmarks of the Change Feed triggers ("how far have I read"). One container for all triggers;
# each trigger uses its own prefix (intake-, reading-, ...). Partition key /id is required by the trigger.
# Created here, not by the trigger: our identities have only data-plane rights in Cosmos.
resource "azurerm_cosmosdb_sql_container" "leases" {
  name                = "leases"
  resource_group_name = azurerm_resource_group.main.name
  account_name        = azurerm_cosmosdb_account.main.name
  database_name       = azurerm_cosmosdb_sql_database.main.name
  partition_key_paths = ["/id"]
}

# Queue that starts module 3 (Privacy). Written only by the Dispatcher.
resource "azurerm_storage_queue" "claim_read" {
  name               = "claim-read"
  storage_account_id = azurerm_storage_account.main.id
}
