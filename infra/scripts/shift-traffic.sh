#!/usr/bin/env bash
# Usage: shift-traffic.sh <resource-group> <app> <new-revision>
# Sends 100% of ingress traffic to <new-revision>, then deactivates every other active revision of the app.
set -euo pipefail
rg="${1:?resource group required}"
app="${2:?app name required}"
new="${3:?new revision name required}"

az containerapp ingress traffic set -g "$rg" -n "$app" --revision-weight "${new}=100" --output none
echo "$app: 100% traffic on $new"

mapfile -t others < <(az containerapp revision list -g "$rg" -n "$app" --query "[?name!='${new}' && properties.active].name" -o tsv)
for revision in "${others[@]}"; do
  [[ -z "$revision" ]] && continue
  az containerapp revision deactivate -g "$rg" -n "$app" --revision "$revision" --output none
  echo "$app: deactivated $revision"
done
