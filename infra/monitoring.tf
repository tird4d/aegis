# Observability: one Application Insights for all modules, so one query shows the path of a claim (spec 03).

resource "azurerm_log_analytics_workspace" "main" {
  name                = "log-${var.prefix}-${local.suffix}"
  resource_group_name = azurerm_resource_group.main.name
  location            = azurerm_resource_group.main.location
  sku                 = "PerGB2018"
  retention_in_days   = 30

  # Cost guard for a prototype: stop ingesting after 0.5 GB per day.
  daily_quota_gb = 0.5

  tags = local.tags
}

resource "azurerm_application_insights" "main" {
  name                = "appi-${var.prefix}-${local.suffix}"
  resource_group_name = azurerm_resource_group.main.name
  location            = azurerm_resource_group.main.location
  workspace_id        = azurerm_log_analytics_workspace.main.id
  application_type    = "web"

  tags = local.tags
}
