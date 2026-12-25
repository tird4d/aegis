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

# ---------- Function App (spec 08, T8.2) ----------

module "privacy_app" {
  source = "./function-app"

  name                = "privacy"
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
    "ClaimQueue__queueServiceUri" = local.queue_endpoint
    "ClaimQueue__credential"      = "managedidentity"
    "ClaimQueue__clientId"        = module.privacy_app.client_id
    "BlobEndpoint"                = azurerm_storage_account.main.primary_blob_endpoint
    "CosmosEndpoint"              = azurerm_cosmosdb_account.main.endpoint
    "AiEndpoint"                  = azurerm_cognitive_account.ai.endpoint
  }
}

# ---------- Data roles of Privacy (spec 08, T8.3): what it reads, and only its own data to write (D.2) ----------

# Cosmos: read through the windows of other modules (D.9).
resource "azurerm_cosmosdb_sql_role_assignment" "privacy_read" {
  for_each            = toset(["claims", "documents"])
  resource_group_name = azurerm_resource_group.main.name
  account_name        = azurerm_cosmosdb_account.main.name
  role_definition_id  = local.cosmos_reader
  principal_id        = module.privacy_app.principal_id
  scope               = "${local.cosmos_container_scope}/${each.key}"
}

# Cosmos: its own containers.
resource "azurerm_cosmosdb_sql_role_assignment" "privacy_write" {
  for_each            = toset(["contexts", "pii-vault"])
  resource_group_name = azurerm_resource_group.main.name
  account_name        = azurerm_cosmosdb_account.main.name
  role_definition_id  = local.cosmos_contributor
  principal_id        = module.privacy_app.principal_id
  scope               = "${local.cosmos_container_scope}/${each.key}"
}

# Blob: read only.
resource "azurerm_role_assignment" "privacy_blob_read" {
  for_each             = toset(["claims-read"])
  scope                = "${local.blob_container_scope}/${each.key}"
  role_definition_name = "Storage Blob Data Reader"
  principal_id         = module.privacy_app.principal_id
}

# Blob: its own container.
resource "azurerm_role_assignment" "privacy_blob_write" {
  for_each             = toset(["claims-safe"])
  scope                = "${local.blob_container_scope}/${each.key}"
  role_definition_name = "Storage Blob Data Contributor"
  principal_id         = module.privacy_app.principal_id
}

# Queue trigger: read and delete messages of its own queue, move failed messages to the poison queue.
# The poison queue is created here, because the identity has rights only on these two queues.
resource "azurerm_storage_queue" "privacy_poison" {
  name               = "claim-read-poison"
  storage_account_id = azurerm_storage_account.main.id
}

# Its trigger queue and poison queue only.
resource "azurerm_role_assignment" "privacy_queue" {
  for_each             = toset(["claim-read", "claim-read-poison"])
  scope                = "${local.queue_scope}/${each.key}"
  role_definition_name = "Storage Queue Data Contributor"
  principal_id         = module.privacy_app.principal_id
  depends_on           = [azurerm_storage_queue.privacy_poison]
}

# Call the AI resource (Content Understanding, Language, Azure OpenAI) with a token.
resource "azurerm_role_assignment" "privacy_ai" {
  scope                = azurerm_cognitive_account.ai.id
  role_definition_name = "Cognitive Services User"
  principal_id         = module.privacy_app.principal_id
}
