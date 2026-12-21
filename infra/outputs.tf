output "resource_group" {
  value = azurerm_resource_group.main.name
}

output "blob_endpoint" {
  description = "Goes into the Function's settings (no key needed)."
  value       = azurerm_storage_account.main.primary_blob_endpoint
}

output "cosmos_endpoint" {
  description = "Goes into the Function's settings (no key needed)."
  value       = azurerm_cosmosdb_account.main.endpoint
}

output "queue_endpoint" {
  description = "Goes into the Function's settings: ClaimQueue__queueServiceUri (no key needed)."
  value       = azurerm_storage_account.main.primary_queue_endpoint
}

output "ai_endpoint" {
  description = "Content Understanding endpoint (Foundry resource)."
  value       = azurerm_cognitive_account.ai.endpoint
}

output "appinsights_connection_string" {
  description = "Goes into APPLICATIONINSIGHTS_CONNECTION_STRING of each Function (local.settings.json, not in git)."
  value       = azurerm_application_insights.main.connection_string
  sensitive   = true
}
