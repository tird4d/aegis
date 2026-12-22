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
