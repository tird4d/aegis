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

output "intake_url" {
  description = "Intake on Azure: POST https://<this>/api/claims"
  value       = module.intake_app.hostname
}

output "review_url" {
  value = "https://${azurerm_container_app.review.ingress[0].fqdn}"
}

# Passwords of the review app are in here: az keyvault secret show --vault-name <name> -n reviewer-0-password
output "key_vault_name" {
  value = azurerm_key_vault.main.name
}

output "acr_login_server" {
  value = azurerm_container_registry.main.login_server
}

output "pipeline_identity_client_id" {
  description = "Goes into the Azure DevOps service connection (manual workload identity federation)."
  value       = azurerm_user_assigned_identity.pipeline.client_id
}
