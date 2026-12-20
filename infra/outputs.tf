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
