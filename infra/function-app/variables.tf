# Inputs of the module: what differs from one Function App to the next.

variable "name" {
  description = "Module name, e.g. intake. Used in all resource names."
  type        = string
}

variable "prefix" {
  type = string
}

variable "suffix" {
  description = "Random suffix: the app name is a public hostname, so it must be globally unique."
  type        = string
}

variable "resource_group_name" {
  type = string
}

variable "location" {
  type = string
}

variable "host_storage_account_id" {
  description = "Storage account for the Functions runtime itself (host storage and code packages), not for business data."
  type        = string
}

variable "host_storage_account_name" {
  type = string
}

variable "host_blob_endpoint" {
  type = string
}

variable "appinsights_connection_string" {
  type      = string
  sensitive = true
}

variable "app_settings" {
  description = "Settings of this module, like local.settings.json without secrets: only addresses."
  type        = map(string)
  default     = {}
}

variable "tags" {
  type    = map(string)
  default = {}
}
