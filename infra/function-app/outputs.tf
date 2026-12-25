output "principal_id" {
  description = "Object id of the app's identity: the module's file gives it its data roles."
  value       = azurerm_user_assigned_identity.app.principal_id
}

output "client_id" {
  value = azurerm_user_assigned_identity.app.client_id
}

output "app_name" {
  value = azurerm_function_app_flex_consumption.app.name
}

output "hostname" {
  value = azurerm_function_app_flex_consumption.app.default_hostname
}
