# Module 2 · Document reading.

# Queue that starts module 2. Only the Dispatcher writes to it later (Q.6); until then we write by hand.
resource "azurerm_storage_queue" "claim_received" {
  name               = "claim-received"
  storage_account_id = azurerm_storage_account.main.id
}

# Metadata, one document per file + the step of module 2. Partition key /claimId (2.2, D.4).
resource "azurerm_cosmosdb_sql_container" "documents" {
  name                = "documents"
  resource_group_name = azurerm_resource_group.main.name
  account_name        = azurerm_cosmosdb_account.main.name
  database_name       = azurerm_cosmosdb_sql_database.main.name
  partition_key_paths = ["/claimId"]
}

# Microsoft Foundry resource (kind AIServices) for Content Understanding, analyzer prebuilt-layout (2.1).
# Later modules use the same resource for Azure OpenAI and the Language PII service.
resource "azurerm_cognitive_account" "ai" {
  name                = "ai-${var.prefix}-${local.suffix}"
  resource_group_name = azurerm_resource_group.main.name
  location            = azurerm_resource_group.main.location
  kind                = "AIServices"
  sku_name            = "S0"

  # A custom subdomain is required for Entra ID (token) authentication.
  custom_subdomain_name = "ai-${var.prefix}-${local.suffix}"

  # No keys: access only with Entra ID identities (decision 1.8).
  local_auth_enabled = false

  tags = local.tags
}

# Markdown of every file (still with raw PII), owned by module 2 (D.2).
# Module 2 only reads the original files in "claims" (module 1); it writes only here (I.13).
resource "azurerm_storage_container" "claims_read" {
  name                  = "claims-read"
  storage_account_id    = azurerm_storage_account.main.id
  container_access_type = "private"
}

# ---------- Function App (spec 08, T8.2) ----------

module "reading_app" {
  source = "./function-app"

  name                = "reading"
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
    "ClaimQueue__clientId"        = module.reading_app.client_id
    "BlobEndpoint"                = azurerm_storage_account.main.primary_blob_endpoint
    "CosmosEndpoint"              = azurerm_cosmosdb_account.main.endpoint
    "AiEndpoint"                  = azurerm_cognitive_account.ai.endpoint
  }
}

# ---------- Data roles of Reading (spec 08, T8.3): what it reads, and only its own data to write (D.2) ----------

# Cosmos: read through the windows of other modules (D.9).
resource "azurerm_cosmosdb_sql_role_assignment" "reading_read" {
  for_each            = toset(["claims"])
  resource_group_name = azurerm_resource_group.main.name
  account_name        = azurerm_cosmosdb_account.main.name
  role_definition_id  = local.cosmos_reader
  principal_id        = module.reading_app.principal_id
  scope               = "${local.cosmos_container_scope}/${each.key}"
}

# Cosmos: its own containers.
resource "azurerm_cosmosdb_sql_role_assignment" "reading_write" {
  for_each            = toset(["documents"])
  resource_group_name = azurerm_resource_group.main.name
  account_name        = azurerm_cosmosdb_account.main.name
  role_definition_id  = local.cosmos_contributor
  principal_id        = module.reading_app.principal_id
  scope               = "${local.cosmos_container_scope}/${each.key}"
}

# Blob: read only.
resource "azurerm_role_assignment" "reading_blob_read" {
  for_each             = toset(["claims"])
  scope                = "${local.blob_container_scope}/${each.key}"
  role_definition_name = "Storage Blob Data Reader"
  principal_id         = module.reading_app.principal_id
}

# Blob: its own container.
resource "azurerm_role_assignment" "reading_blob_write" {
  for_each             = toset(["claims-read"])
  scope                = "${local.blob_container_scope}/${each.key}"
  role_definition_name = "Storage Blob Data Contributor"
  principal_id         = module.reading_app.principal_id
}

# Queue trigger: read and delete messages of its own queue, move failed messages to the poison queue.
# The poison queue is created here, because the identity has rights only on these two queues.
resource "azurerm_storage_queue" "reading_poison" {
  name               = "claim-received-poison"
  storage_account_id = azurerm_storage_account.main.id
}

# Its trigger queue and poison queue only.
resource "azurerm_role_assignment" "reading_queue" {
  for_each             = toset(["claim-received", "claim-received-poison"])
  scope                = "${local.queue_scope}/${each.key}"
  role_definition_name = "Storage Queue Data Contributor"
  principal_id         = module.reading_app.principal_id
  depends_on           = [azurerm_storage_queue.reading_poison]
}

# Call the AI resource (Content Understanding, Language, Azure OpenAI) with a token.
resource "azurerm_role_assignment" "reading_ai" {
  scope                = azurerm_cognitive_account.ai.id
  role_definition_name = "Cognitive Services User"
  principal_id         = module.reading_app.principal_id
}
