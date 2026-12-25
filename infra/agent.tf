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

# ---------- Function App (spec 08, T8.2) ----------

module "agent_app" {
  source = "./function-app"

  name                = "agent"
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
    "ClaimQueue__clientId"        = module.agent_app.client_id
    "BlobEndpoint"                = azurerm_storage_account.main.primary_blob_endpoint
    "CosmosEndpoint"              = azurerm_cosmosdb_account.main.endpoint
    "AiEndpoint"                  = azurerm_cognitive_account.ai.endpoint
    "ModelDeployment"             = azurerm_cognitive_deployment.extraction_model.name
  }
}

# ---------- Data roles of Agent (and module 6) (spec 08, T8.3): what it reads, and only its own data to write (D.2) ----------

# Cosmos: read through the windows of other modules (D.9).
resource "azurerm_cosmosdb_sql_role_assignment" "agent_read" {
  for_each            = toset(["claims", "documents", "contexts", "extractions", "policies"])
  resource_group_name = azurerm_resource_group.main.name
  account_name        = azurerm_cosmosdb_account.main.name
  role_definition_id  = local.cosmos_reader
  principal_id        = module.agent_app.principal_id
  scope               = "${local.cosmos_container_scope}/${each.key}"
}

# Cosmos: its own containers.
resource "azurerm_cosmosdb_sql_role_assignment" "agent_write" {
  for_each            = toset(["agent-runs"])
  resource_group_name = azurerm_resource_group.main.name
  account_name        = azurerm_cosmosdb_account.main.name
  role_definition_id  = local.cosmos_contributor
  principal_id        = module.agent_app.principal_id
  scope               = "${local.cosmos_container_scope}/${each.key}"
}

# Blob: read only.
resource "azurerm_role_assignment" "agent_blob_read" {
  for_each             = toset(["claims-read", "claims-safe"])
  scope                = "${local.blob_container_scope}/${each.key}"
  role_definition_name = "Storage Blob Data Reader"
  principal_id         = module.agent_app.principal_id
}

# Queue trigger: read and delete messages of its own queue, move failed messages to the poison queue.
# The poison queue is created here, because the identity has rights only on these two queues.
resource "azurerm_storage_queue" "agent_poison" {
  name               = "claim-extracted-poison"
  storage_account_id = azurerm_storage_account.main.id
}

# Its trigger queue and poison queue only.
resource "azurerm_role_assignment" "agent_queue" {
  for_each             = toset(["claim-extracted", "claim-extracted-poison"])
  scope                = "${local.queue_scope}/${each.key}"
  role_definition_name = "Storage Queue Data Contributor"
  principal_id         = module.agent_app.principal_id
  depends_on           = [azurerm_storage_queue.agent_poison]
}

# Call the AI resource (Content Understanding, Language, Azure OpenAI) with a token.
resource "azurerm_role_assignment" "agent_ai" {
  scope                = azurerm_cognitive_account.ai.id
  role_definition_name = "Cognitive Services User"
  principal_id         = module.agent_app.principal_id
}
