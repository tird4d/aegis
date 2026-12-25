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

# ---------- Function App (spec 08, T8.2) ----------

module "dispatcher_app" {
  source = "./function-app"

  name                = "dispatcher"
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
    "Cosmos__accountEndpoint" = azurerm_cosmosdb_account.main.endpoint
    "Cosmos__credential"      = "managedidentity"
    "Cosmos__clientId"        = module.dispatcher_app.client_id
    "QueueEndpoint"           = local.queue_endpoint
  }
}

# ---------- Data roles of the Dispatcher (spec 08, T8.3) ----------
# Reads the Change Feed of four containers, keeps its bookmarks in "leases", and is the only writer to queues (Q.6).

# Change Feed: read only.
resource "azurerm_cosmosdb_sql_role_assignment" "dispatcher_read" {
  for_each            = toset(["claims", "documents", "contexts", "extractions"])
  resource_group_name = azurerm_resource_group.main.name
  account_name        = azurerm_cosmosdb_account.main.name
  role_definition_id  = local.cosmos_reader
  principal_id        = module.dispatcher_app.principal_id
  scope               = "${local.cosmos_container_scope}/${each.key}"
}

# Bookmarks: the only container it writes to.
resource "azurerm_cosmosdb_sql_role_assignment" "dispatcher_leases" {
  for_each            = toset(["leases"])
  resource_group_name = azurerm_resource_group.main.name
  account_name        = azurerm_cosmosdb_account.main.name
  role_definition_id  = local.cosmos_contributor
  principal_id        = module.dispatcher_app.principal_id
  scope               = "${local.cosmos_container_scope}/${each.key}"
}

# Send only: it cannot read or delete messages.
resource "azurerm_role_assignment" "dispatcher_queue" {
  for_each             = toset(["claim-received", "claim-read", "claim-redacted", "claim-extracted"])
  scope                = "${local.queue_scope}/${each.key}"
  role_definition_name = "Storage Queue Data Message Sender"
  principal_id         = module.dispatcher_app.principal_id
}
