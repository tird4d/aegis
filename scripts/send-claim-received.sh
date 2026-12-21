#!/usr/bin/env bash
# Puts a "claim-received" message into the queue by hand (until the Dispatcher does it, Q.6).
# Usage: scripts/send-claim-received.sh <claimId>
set -euo pipefail

claim_id="${1:?Usage: $0 <claimId>}"
correlation_id="$(cat /proc/sys/kernel/random/uuid)"

az storage message put \
  --account-name staegisemux32 --auth-mode login \
  --queue-name claim-received \
  --content "{\"claimId\":\"$claim_id\",\"correlationId\":\"$correlation_id\",\"version\":1}" \
  --only-show-errors -o none

echo "Sent claim-received for claim $claim_id"
