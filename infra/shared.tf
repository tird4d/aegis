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
