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

# Demo logins of the review app, in the order of "Users" in appsettings.json.
output "review_passwords" {
  value     = random_password.reviewer[*].result
  sensitive = true
}

output "acr_login_server" {
  value = azurerm_container_registry.main.login_server
}

output "pipeline_identity_client_id" {
  description = "Goes into the Azure DevOps service connection (manual workload identity federation)."
  value       = azurerm_user_assigned_identity.pipeline.client_id
}
