# Module 7 · Human review.

# The human's final decision (7.2), owner module 7: one "decision" document per claim
# (letter with tokens, followed the agent or not) and the step.
resource "azurerm_cosmosdb_sql_container" "decisions" {
  name                = "decisions"
  resource_group_name = azurerm_resource_group.main.name
  account_name        = azurerm_cosmosdb_account.main.name
  database_name       = azurerm_cosmosdb_sql_database.main.name
  partition_key_paths = ["/claimId"]
}

# ---------- Hosting of module 7 (spec 08, T8.5): container image in ACR, app on Container Apps ----------

# Private image registry (like AWS ECR). Basic tier; no admin user: the app pulls with its identity.
resource "azurerm_container_registry" "main" {
  name                = "acr${var.prefix}${local.suffix}"
  resource_group_name = azurerm_resource_group.main.name
  location            = azurerm_resource_group.main.location
  sku                 = "Basic"
  admin_enabled       = false
  tags                = local.tags
}

# Identity of the Review app, created before the app (decision 15).
resource "azurerm_user_assigned_identity" "review" {
  name                = "id-${var.prefix}-review"
  resource_group_name = azurerm_resource_group.main.name
  location            = azurerm_resource_group.main.location
  tags                = local.tags
}

# Pull images from the registry, nothing else.
resource "azurerm_role_assignment" "review_acr" {
  scope                = azurerm_container_registry.main.id
  role_definition_name = "AcrPull"
  principal_id         = azurerm_user_assigned_identity.review.principal_id
}

# Data roles: reads the windows of modules 1, 2, 4, 5 and the vault (only module 7, 7.3); writes only "decisions".
resource "azurerm_cosmosdb_sql_role_assignment" "review_read" {
  for_each            = toset(["claims", "documents", "extractions", "agent-runs", "pii-vault"])
  resource_group_name = azurerm_resource_group.main.name
  account_name        = azurerm_cosmosdb_account.main.name
  role_definition_id  = local.cosmos_reader
  principal_id        = azurerm_user_assigned_identity.review.principal_id
  scope               = "${local.cosmos_container_scope}/${each.key}"
}

resource "azurerm_cosmosdb_sql_role_assignment" "review_write" {
  resource_group_name = azurerm_resource_group.main.name
  account_name        = azurerm_cosmosdb_account.main.name
  role_definition_id  = local.cosmos_contributor
  principal_id        = azurerm_user_assigned_identity.review.principal_id
  scope               = "${local.cosmos_container_scope}/${azurerm_cosmosdb_sql_container.decisions.name}"
}

# Blob: read only, the original files for the document preview (spec 10, decision I).
resource "azurerm_role_assignment" "review_blob_read" {
  scope                = "${local.blob_container_scope}/claims"
  role_definition_name = "Storage Blob Data Reader"
  principal_id         = azurerm_user_assigned_identity.review.principal_id
}

# Environment = the shared "cluster" for container apps; logs go to the existing Log Analytics workspace.
# Consumption only: no fixed cost, billed per second of use.
resource "azurerm_container_app_environment" "main" {
  name                       = "cae-${var.prefix}"
  resource_group_name        = azurerm_resource_group.main.name
  location                   = azurerm_resource_group.main.location
  log_analytics_workspace_id = azurerm_log_analytics_workspace.main.id
  tags                       = local.tags

  # Azure adds this serverless profile by itself; written here so Terraform does not try to remove it.
  workload_profile {
    name                  = "Consumption"
    workload_profile_type = "Consumption"
  }
}

# Temporary until T8.6 (Entra): the function key of Intake, so the form can call Intake on Azure.
data "azurerm_function_app_host_keys" "intake" {
  name                = module.intake_app.app_name
  resource_group_name = azurerm_resource_group.main.name
}

# Passwords of the two demo claims handlers (decision 7.8). Order = "Users" in appsettings.json.
# Read them after the apply: terraform output -json review_passwords
resource "random_password" "reviewer" {
  count   = 2
  length  = 20
  special = false # easy to copy
}

resource "azurerm_container_app" "review" {
  name                         = "ca-${var.prefix}-review"
  resource_group_name          = azurerm_resource_group.main.name
  container_app_environment_id = azurerm_container_app_environment.main.id
  revision_mode                = "Single"
  workload_profile_name        = "Consumption"
  tags                         = local.tags

  identity {
    type         = "UserAssigned"
    identity_ids = [azurerm_user_assigned_identity.review.id]
  }

  registry {
    server   = azurerm_container_registry.main.login_server
    identity = azurerm_user_assigned_identity.review.id
  }

  # Values the app must not show in plain text in the portal.
  secret {
    name  = "appinsights"
    value = azurerm_application_insights.main.connection_string
  }
  secret {
    name  = "intake-key"
    value = data.azurerm_function_app_host_keys.intake.default_function_key
  }
  dynamic "secret" {
    for_each = random_password.reviewer
    content {
      name  = "reviewer-${secret.key}"
      value = secret.value.result
    }
  }

  ingress {
    external_enabled = true # public HTTPS address; /review and /evaluation need the login (decision 7.8)
    target_port      = 8080
    traffic_weight {
      latest_revision = true
      percentage      = 100
    }
  }

  template {
    # Scale to zero: no cost while nobody uses it. Max 1: Blazor Server keeps the user's state in memory
    # (SignalR connection), so one replica avoids sticky sessions.
    min_replicas = 0
    max_replicas = 1

    container {
      name   = "review"
      image  = "${azurerm_container_registry.main.login_server}/review:${var.review_image_tag}"
      cpu    = 0.5
      memory = "1Gi"

      env {
        name  = "CosmosEndpoint"
        value = azurerm_cosmosdb_account.main.endpoint
      }
      env {
        name  = "BlobEndpoint"
        value = azurerm_storage_account.main.primary_blob_endpoint
      }
      env {
        name  = "IntakeUrl"
        value = "https://${module.intake_app.hostname}/api/"
      }
      env {
        name  = "AZURE_CLIENT_ID"
        value = azurerm_user_assigned_identity.review.client_id
      }
      env {
        name  = "AZURE_TOKEN_CREDENTIALS"
        value = "prod"
      }
      env {
        name        = "APPLICATIONINSIGHTS_CONNECTION_STRING"
        secret_name = "appinsights"
      }
      env {
        name        = "IntakeFunctionKey"
        secret_name = "intake-key"
      }
      dynamic "env" {
        for_each = random_password.reviewer
        content {
          name        = "Users__${env.key}__Password" # fills Users[n].Password of appsettings.json
          secret_name = "reviewer-${env.key}"
        }
      }
      # HTTPS ends at the ingress; the app reads from its headers that the visitor used https.
      env {
        name  = "ASPNETCORE_FORWARDEDHEADERS_ENABLED"
        value = "true"
      }
    }
  }

  # The image belongs to the pipeline (it sets review:<commit>); Terraform must not set it back to v1.
  lifecycle {
    ignore_changes = [template[0].container[0].image]
  }

  depends_on = [azurerm_role_assignment.review_acr]
}
