# Module 4 · Fact extraction. The LLM runs on the existing Foundry resource (reading.tf).

# The model (4.15, spec 05 decision C): newest mini in the EU data zone (checked 22.12.2026,
# retirement 2027-09-21), pinned version. Data Zone Standard = requests are processed only inside the EU data zone.
resource "azurerm_cognitive_deployment" "extraction_model" {
  name                 = "gpt-5.4-mini"
  cognitive_account_id = azurerm_cognitive_account.ai.id

  model {
    format  = "OpenAI"
    name    = "gpt-5.4-mini"
    version = "2026-03-17"
  }

  sku {
    name     = "DataZoneStandard"
    capacity = 50 # thousand tokens per minute; enough for a prototype
  }

  # Pinned: no automatic switch to a newer model version (results must stay comparable).
  version_upgrade_option = "NoAutoUpgrade"
}

# Results of module 4: one document per file, one "facts" document, the step (4.14).
resource "azurerm_cosmosdb_sql_container" "extractions" {
  name                = "extractions"
  resource_group_name = azurerm_resource_group.main.name
  account_name        = azurerm_cosmosdb_account.main.name
  database_name       = azurerm_cosmosdb_sql_database.main.name
  partition_key_paths = ["/claimId"]
}

# Queue that starts module 5 (agent). Written only by the Dispatcher (Q.6).
resource "azurerm_storage_queue" "claim_extracted" {
  name               = "claim-extracted"
  storage_account_id = azurerm_storage_account.main.id
}

# ---------- Function App (spec 08, T8.2) ----------

module "extraction_app" {
  source = "./function-app"

  name                = "extraction"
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
    "ClaimQueue__clientId"        = module.extraction_app.client_id
    "BlobEndpoint"                = azurerm_storage_account.main.primary_blob_endpoint
    "CosmosEndpoint"              = azurerm_cosmosdb_account.main.endpoint
    "AiEndpoint"                  = azurerm_cognitive_account.ai.endpoint
    "ModelDeployment"             = azurerm_cognitive_deployment.extraction_model.name
  }
}

# ---------- Data roles of Extraction (spec 08, T8.3): what it reads, and only its own data to write (D.2) ----------

# Cosmos: read through the windows of other modules (D.9).
resource "azurerm_cosmosdb_sql_role_assignment" "extraction_read" {
  for_each            = toset(["documents", "contexts"])
  resource_group_name = azurerm_resource_group.main.name
  account_name        = azurerm_cosmosdb_account.main.name
  role_definition_id  = local.cosmos_reader
  principal_id        = module.extraction_app.principal_id
  scope               = "${local.cosmos_container_scope}/${each.key}"
}

# Cosmos: its own containers.
resource "azurerm_cosmosdb_sql_role_assignment" "extraction_write" {
  for_each            = toset(["extractions"])
  resource_group_name = azurerm_resource_group.main.name
  account_name        = azurerm_cosmosdb_account.main.name
  role_definition_id  = local.cosmos_contributor
  principal_id        = module.extraction_app.principal_id
  scope               = "${local.cosmos_container_scope}/${each.key}"
}

# Blob: read only.
resource "azurerm_role_assignment" "extraction_blob_read" {
  for_each             = toset(["claims-read", "claims-safe"])
  scope                = "${local.blob_container_scope}/${each.key}"
  role_definition_name = "Storage Blob Data Reader"
  principal_id         = module.extraction_app.principal_id
}

# Queue trigger: read and delete messages of its own queue, move failed messages to the poison queue.
# The poison queue is created here, because the identity has rights only on these two queues.
resource "azurerm_storage_queue" "extraction_poison" {
  name               = "claim-redacted-poison"
  storage_account_id = azurerm_storage_account.main.id
}

# Its trigger queue and poison queue only.
resource "azurerm_role_assignment" "extraction_queue" {
  for_each             = toset(["claim-redacted", "claim-redacted-poison"])
  scope                = "${local.queue_scope}/${each.key}"
  role_definition_name = "Storage Queue Data Contributor"
  principal_id         = module.extraction_app.principal_id
  depends_on           = [azurerm_storage_queue.extraction_poison]
}

# Call the AI resource (Content Understanding, Language, Azure OpenAI) with a token.
resource "azurerm_role_assignment" "extraction_ai" {
  scope                = azurerm_cognitive_account.ai.id
  role_definition_name = "Cognitive Services User"
  principal_id         = module.extraction_app.principal_id
}
