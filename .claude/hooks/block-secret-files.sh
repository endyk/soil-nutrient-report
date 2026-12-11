#!/usr/bin/env bash
# PreToolUse hook: refuse edits to .env files (except .env.example) so secrets never land in the repo.
# Claude Code passes the tool call as JSON on stdin; exit code 2 blocks the call and shows stderr to Claude.
set -euo pipefail

input="$(cat)"
path="$(printf '%s' "$input" | grep -o '"file_path"[[:space:]]*:[[:space:]]*"[^"]*"' | head -n1 | sed 's/.*:[[:space:]]*"\(.*\)"/\1/')"
name="$(basename -- "${path:-}")"

case "$name" in
  .env.example) exit 0 ;;
  .env|.env.*)
    echo "Blocked: $name may hold secrets. Put config in appsettings*.json or the deploy workflow, never in a committed .env." >&2
    exit 2
    ;;
esac
exit 0
