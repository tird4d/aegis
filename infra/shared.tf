# Shared platform: resource group, one Storage account, one Cosmos DB account and database.
# Each module adds its own containers, queues and services in its own file (intake.tf, reading.tf, ...).

# Storage and Cosmos DB account names must be globally unique, so they get a short random suffix.
resource "random_string" "suffix" {
  length  = 6
  special = false
  upper   = false
}

locals {
  suffix = random_string.suffix.result
  tags = {
    project = "aegis"
  }
}

resource "azurerm_resource_group" "main" {
  name     = "rg-${var.prefix}"
  location = var.location
  tags     = local.tags
}

# ---------- Storage account: shared by all modules (blobs and queues) ----------

resource "azurerm_storage_account" "main" {
  name                     = "st${var.prefix}${local.suffix}"
  resource_group_name      = azurerm_resource_group.main.name
  location                 = azurerm_resource_group.main.location
  account_tier             = "Standard"
  account_replication_type = "LRS"
  min_tls_version          = "TLS1_2"

  # No keys, no public blobs: access only with Entra ID identities (decision 1.8).
  shared_access_key_enabled       = false
  allow_nested_items_to_be_public = false

  tags = local.tags
}

# ---------- Cosmos DB: one account, one database, one container per module (D.1) ----------

resource "azurerm_cosmosdb_account" "main" {
  name                = "cosmos-${var.prefix}-${local.suffix}"
  resource_group_name = azurerm_resource_group.main.name
  location            = azurerm_resource_group.main.location
  offer_type          = "Standard"
  kind                = "GlobalDocumentDB"

  free_tier_enabled = true

  # No keys: access only with Entra ID identities (decision 1.8).
  local_authentication_enabled = false

  consistency_policy {
    consistency_level = "Session"
  }

  geo_location {
    location          = azurerm_resource_group.main.location
    failover_priority = 0
  }

  tags = local.tags
}

# Shared throughput: 1000 RU/s for all containers = exactly the free tier amount.
resource "azurerm_cosmosdb_sql_database" "main" {
  name                = "claimscopilot"
  resource_group_name = azurerm_resource_group.main.name
  account_name        = azurerm_cosmosdb_account.main.name
  throughput          = 1000
}

# ---------- Storage account for the Functions runtime (decision 15) ----------
# Host storage (locks, keys) and code packages of all Function Apps. Separate from the business data above:
# the runtime needs Blob Data Owner on its account, and that role must not reach the claim files.
resource "azurerm_storage_account" "host" {
  name                     = "sthost${var.prefix}${local.suffix}"
  resource_group_name      = azurerm_resource_group.main.name
  location                 = azurerm_resource_group.main.location
  account_tier             = "Standard"
  account_replication_type = "LRS"
  min_tls_version          = "TLS1_2"

  shared_access_key_enabled       = false
  allow_nested_items_to_be_public = false

  tags = local.tags
}

# ---------- Helpers for the data roles of each module (decision 15) ----------
locals {
  # Built-in Cosmos DB data-plane roles (fixed ids).
  cosmos_reader      = "${azurerm_cosmosdb_account.main.id}/sqlRoleDefinitions/00000000-0000-0000-0000-000000000001"
  cosmos_contributor = "${azurerm_cosmosdb_account.main.id}/sqlRoleDefinitions/00000000-0000-0000-0000-000000000002"
  # Scope of one Cosmos container: append the container name.
  cosmos_container_scope = "${azurerm_cosmosdb_account.main.id}/dbs/${azurerm_cosmosdb_sql_database.main.name}/colls"
  # Scope of one blob container or queue: append the name.
  blob_container_scope = "${azurerm_storage_account.main.id}/blobServices/default/containers"
  queue_scope          = "${azurerm_storage_account.main.id}/queueServices/default/queues"

  # Settings every module with a queue trigger needs: the queue connection "ClaimQueue" with the app's identity.
  queue_endpoint = azurerm_storage_account.main.primary_queue_endpoint
}
