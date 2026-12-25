# Identity of the Azure DevOps pipeline (spec 08, T8.7). Workload identity federation: Azure DevOps gets a
# short-lived token for this identity per run; no secret is stored anywhere.
# Rights: deploy code to the 7 apps, nothing else (no data, no role assignments, no new resources).

resource "azurerm_user_assigned_identity" "pipeline" {
  name                = "id-${var.prefix}-pipeline"
  resource_group_name = azurerm_resource_group.main.name
  location            = azurerm_resource_group.main.location
  tags                = local.tags
}

# Upload a zip to each Function App.
resource "azurerm_role_assignment" "pipeline_functions" {
  for_each = {
    intake     = module.intake_app.app_id
    dispatcher = module.dispatcher_app.app_id
    reading    = module.reading_app.app_id
    privacy    = module.privacy_app.app_id
    extraction = module.extraction_app.app_id
    agent      = module.agent_app.app_id
  }
  scope                = each.value
  role_definition_name = "Website Contributor"
  principal_id         = azurerm_user_assigned_identity.pipeline.principal_id
}

# Build images inside the registry (az acr build) and push them.
resource "azurerm_role_assignment" "pipeline_acr" {
  scope                = azurerm_container_registry.main.id
  role_definition_name = "Contributor"
  principal_id         = azurerm_user_assigned_identity.pipeline.principal_id
}

# Switch the Review app to a new image.
resource "azurerm_role_assignment" "pipeline_review" {
  scope                = azurerm_container_app.review.id
  role_definition_name = "Contributor"
  principal_id         = azurerm_user_assigned_identity.pipeline.principal_id
}

# The trust between Azure DevOps and the identity. Issuer and subject are shown by Azure DevOps when the
# service connection "aegis-azure" is created (manual workload identity federation); until then: no credential.
resource "azurerm_federated_identity_credential" "pipeline" {
  count               = var.devops_subject == "" ? 0 : 1
  name                = "azure-devops"
  resource_group_name = azurerm_resource_group.main.name
  parent_id           = azurerm_user_assigned_identity.pipeline.id
  audience            = ["api://AzureADTokenExchange"]
  issuer              = var.devops_issuer
  subject             = var.devops_subject
}
