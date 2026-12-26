# Key Vault: the one place for passwords that people need (decision 7.8). Azure calls between our own
# services need no secret at all, they use Entra identities (1.8).

resource "azurerm_key_vault" "main" {
  name                       = "kv-${var.prefix}-${local.suffix}"
  resource_group_name        = azurerm_resource_group.main.name
  location                   = azurerm_resource_group.main.location
  tenant_id                  = data.azurerm_client_config.current.tenant_id
  sku_name                   = "standard"
  rbac_authorization_enabled = true # access by roles, like Blob and Cosmos
  soft_delete_retention_days = 7
  tags                       = local.tags
}

# The developer writes the secrets (Terraform runs as this user) and may read them.
resource "azurerm_role_assignment" "dev_vault" {
  scope                = azurerm_key_vault.main.id
  role_definition_name = "Key Vault Secrets Officer"
  principal_id         = data.azurerm_client_config.current.object_id
}

# Passwords of the two demo claims handlers. Order = "Users" in appsettings.json.
resource "random_password" "reviewer" {
  count   = 2
  length  = 20
  special = false # easy to copy
}

resource "azurerm_key_vault_secret" "reviewer" {
  count        = 2
  name         = "reviewer-${count.index}-password"
  value        = random_password.reviewer[count.index].result
  content_type = "Login of the review app: Users[${count.index}] in appsettings.json"
  key_vault_id = azurerm_key_vault.main.id
  depends_on   = [azurerm_role_assignment.dev_vault]
}

# The review app may read only these two secrets, not the whole vault.
resource "azurerm_role_assignment" "review_secret" {
  count                = 2
  scope                = azurerm_key_vault_secret.reviewer[count.index].resource_versionless_id
  role_definition_name = "Key Vault Secrets User"
  principal_id         = azurerm_user_assigned_identity.review.principal_id
}
