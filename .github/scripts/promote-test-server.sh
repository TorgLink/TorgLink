#!/usr/bin/env bash
# Promote / refresh a ShortP2P messenger server on a remote test host over SSH.
# Intended for GitHub Actions workflow_dispatch (Maintainer-only on TorgLink/TorgLink).
#
# Required env (values from Actions secrets / inputs — never commit real secrets):
#   SSH_HOST          — host IP or DNS (e.g. 103.195.5.190)
#   SSH_USER          — SSH login
#   SSH_KEY           — private key PEM (session / secret only)
#   DEPLOY_PATH       — absolute path on the remote with ShortP2P checkout (or compose project)
#   DEPLOY_CMD        — remote shell command to rebuild/restart (quoted string)
# Optional:
#   SSH_PORT          — default 22
#   API_BASE_URL      — public Base URL for a post-check hint (e.g. https://host:51111)
#   TARGET_LABEL      — human label for logs (dev-community | community)
set -euo pipefail

: "${SSH_HOST:?SSH_HOST is required}"
: "${SSH_USER:?SSH_USER is required}"
: "${SSH_KEY:?SSH_KEY is required}"
: "${DEPLOY_PATH:?DEPLOY_PATH is required}"
: "${DEPLOY_CMD:?DEPLOY_CMD is required}"

SSH_PORT="${SSH_PORT:-22}"
TARGET_LABEL="${TARGET_LABEL:-test-server}"
API_BASE_URL="${API_BASE_URL:-}"

umask 077
key_file="$(mktemp)"
cleanup() { rm -f "${key_file}"; }
trap cleanup EXIT

printf '%s\n' "${SSH_KEY}" > "${key_file}"
chmod 600 "${key_file}"

ssh_opts=(
  -i "${key_file}"
  -p "${SSH_PORT}"
  -o IdentitiesOnly=yes
  -o StrictHostKeyChecking=accept-new
  -o BatchMode=yes
)

echo "Promoting ${TARGET_LABEL} at ${SSH_USER}@${SSH_HOST}:${SSH_PORT}"
echo "Remote path: ${DEPLOY_PATH}"

# shellcheck disable=SC2029
ssh "${ssh_opts[@]}" "${SSH_USER}@${SSH_HOST}" \
  "set -euo pipefail; cd \"${DEPLOY_PATH}\"; ${DEPLOY_CMD}"

echo "Remote command finished for ${TARGET_LABEL}."
if [[ -n "${API_BASE_URL}" ]]; then
  echo "Expected public Base URL: ${API_BASE_URL}"
fi
