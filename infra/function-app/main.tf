# One Function App on Flex Consumption with its own identity (decisions 8 and 15).
# Used once per module, like a function called with different arguments.
# The module's own data roles (its containers, queues) are NOT here: they stay in the module's file (intake.tf, ...).

# Identity first, before the app: its roles exist before the first start (no 403 at startup).
resource "azurerm_user_assigned_identity" "app" {
  name                = "id-${var.prefix}-${var.name}"
  resource_group_name = var.resource_group_name
  location            = var.location
  tags                = var.tags
}

# Flex Consumption allows one app per plan. A plan costs nothing while no code runs.
resource "azurerm_service_plan" "app" {
  name                = "plan-${var.prefix}-${var.name}"
  resource_group_name = var.resource_group_name
  location            = var.location
  os_type             = "Linux"
  sku_name            = "FC1" # FC1 = Flex Consumption
  tags                = var.tags
}

# The built code (a zip) lives here; every new instance takes it from this container.
resource "azurerm_storage_container" "deploy" {
  name                  = "deploy-${var.name}"
  storage_account_id    = var.host_storage_account_id
  container_access_type = "private"
}

# Host storage: the runtime keeps locks, keys and the code package in the host storage account.
# Blob Data Owner is the minimum the runtime needs; Table for its diagnostic events.
resource "azurerm_role_assignment" "host_blob" {
  scope                = var.host_storage_account_id
  role_definition_name = "Storage Blob Data Owner"
  principal_id         = azurerm_user_assigned_identity.app.principal_id
}

resource "azurerm_role_assignment" "host_table" {
  scope                = var.host_storage_account_id
  role_definition_name = "Storage Table Data Contributor"
  principal_id         = azurerm_user_assigned_identity.app.principal_id
}

resource "azurerm_function_app_flex_consumption" "app" {
  name                = "func-${var.prefix}-${var.name}-${var.suffix}"
  resource_group_name = var.resource_group_name
  location            = var.location
  service_plan_id     = azurerm_service_plan.app.id

  # Where the code package is, and how the platform reads it: with our identity, no key.
  storage_container_type            = "blobContainer"
  storage_container_endpoint        = "${var.host_blob_endpoint}${azurerm_storage_container.deploy.name}"
  storage_authentication_type       = "UserAssignedIdentity"
  storage_user_assigned_identity_id = azurerm_user_assigned_identity.app.id

  runtime_name    = "dotnet-isolated"
  runtime_version = "10.0"

  instance_memory_in_mb  = 2048 # default size
  maximum_instance_count = 10   # cost guard for a prototype

  identity {
    type         = "UserAssigned"
    identity_ids = [azurerm_user_assigned_identity.app.id]
  }

  site_config {
    application_insights_connection_string = var.appinsights_connection_string
  }

  app_settings = merge({
    # Host storage with the identity (shared keys are turned off).
    "AzureWebJobsStorage__accountName" = var.host_storage_account_name
    "AzureWebJobsStorage__credential"  = "managedidentity"
    "AzureWebJobsStorage__clientId"    = azurerm_user_assigned_identity.app.client_id

    # DefaultAzureCredential in our code: which identity to use, and only production credentials.
    "AZURE_CLIENT_ID"         = azurerm_user_assigned_identity.app.client_id
    "AZURE_TOKEN_CREDENTIALS" = "prod"
  }, var.app_settings)

  tags = var.tags

  # The roles for host storage must exist before the app starts.
  depends_on = [azurerm_role_assignment.host_blob, azurerm_role_assignment.host_table]
}
