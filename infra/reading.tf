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
