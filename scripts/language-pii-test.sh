#!/usr/bin/env bash
# Why three detection layers (decision 3.1)? This script shows it on the Cologne invoice.
# It sends a markdown file to Azure AI Language PII and prints every entity it finds.
# Expected (21.12.2026, model 2026-05-01): names found even in alt texts and comments,
# but the email is labelled "Organization" and the tax id DE12345678 is not found at all.
#
# Usage: scripts/language-pii-test.sh <file.md>      (needs `az login`, role Cognitive Services User)
# Get a markdown file from module 2, e.g.:
#   az storage blob download --account-name staegisemux32 --container-name claims-read \
#     --auth-mode login --name <claimId>/<fileId>.md --file cologne.md
set -euo pipefail

file="${1:?usage: $0 <file.md>}"
endpoint="https://ai-aegis-emux32.cognitiveservices.azure.com"

# Entra token instead of a key (decision 1.8).
token=$(az account get-access-token --resource https://cognitiveservices.azure.com --query accessToken -o tsv)

# Build the request body with Python, so quotes and line breaks in the text are escaped correctly.
body=$(python3 -c '
import json, sys
text = open(sys.argv[1], encoding="utf-8").read()
print(json.dumps({
    "kind": "PiiEntityRecognition",
    "parameters": {"modelVersion": "latest", "loggingOptOut": True},
    "analysisInput": {"documents": [{"id": "1", "language": "de", "text": text}]},
}))' "$file")

curl -s -X POST "$endpoint/language/:analyze-text?api-version=2024-11-01" \
  -H "Authorization: Bearer $token" -H "Content-Type: application/json" --data "$body" |
python3 -c '
import json, sys
r = json.load(sys.stdin)
if "error" in r:
    sys.exit(r["error"])
print("model version:", r["results"]["modelVersion"])
for e in r["results"]["documents"][0]["entities"]:
    print("{:<14} {:.2f}  {!r}".format(e["category"], e["confidenceScore"], e["text"]))'
