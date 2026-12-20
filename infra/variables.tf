variable "subscription_id" {
  description = "Azure subscription to deploy into. Set in terraform.tfvars (not in git)."
  type        = string
}

variable "location" {
  description = "One EU region for everything; swedencentral also has the AI services we need later."
  type        = string
  default     = "swedencentral"
}

variable "prefix" {
  description = "Prefix for all resource names."
  type        = string
  default     = "aegis"
}
