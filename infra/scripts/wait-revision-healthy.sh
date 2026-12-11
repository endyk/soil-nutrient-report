#!/usr/bin/env bash
# Usage: wait-revision-healthy.sh <resource-group> <app> <revision> [timeout-seconds]
# Polls a Container Apps revision until it reports Healthy (its readiness probe on /health passes). Fails on timeout.
set -euo pipefail
rg="${1:?resource group required}"
app="${2:?app name required}"
revision="${3:?revision name required}"
timeout="${4:-300}"

deadline=$((SECONDS + timeout))
while (( SECONDS < deadline )); do
  health="$(az containerapp revision show -g "$rg" -n "$app" --revision "$revision" --query 'properties.healthState' -o tsv)"
  running="$(az containerapp revision show -g "$rg" -n "$app" --revision "$revision" --query 'properties.runningState' -o tsv)"
  echo "$app/$revision health=$health running=$running"
  if [[ "$health" == "Healthy" ]]; then exit 0; fi
  if [[ "$running" == "Failed" || "$health" == "Unhealthy" ]]; then
    echo "Revision $revision of $app is not healthy." >&2
    exit 1
  fi
  sleep 10
done
echo "Timed out after ${timeout}s waiting for $app/$revision to become Healthy." >&2
exit 1
