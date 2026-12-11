#!/usr/bin/env bash
# Usage: rollback.sh <resource-group> <app> <previous-revision>
# Reactivates a previously deactivated revision, sends it 100% of traffic, deactivates the others.
# List candidates first:  az containerapp revision list -g <rg> -n <app> -o table
set -euo pipefail
rg="${1:?resource group required}"
app="${2:?app name required}"
previous="${3:?previous revision name required}"

az containerapp revision activate -g "$rg" -n "$app" --revision "$previous" --output none
"$(dirname "$0")/wait-revision-healthy.sh" "$rg" "$app" "$previous"
"$(dirname "$0")/shift-traffic.sh" "$rg" "$app" "$previous"
