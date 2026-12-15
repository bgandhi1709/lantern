#!/usr/bin/env bash
# Applies every Lantern.Migrator script the database has not run yet, then grants the app identity read and write.
# Runs as the signed-in identity, which must be the SQL server's Entra admin. The runner's address is let through
# the server firewall only while the migrator runs. A server that does not exist yet (the first release, before
# Bicep creates it) is skipped; the release calls this again after Bicep.
#
# A serverless database that has paused wakes on its first login, which can take longer than one connection allows,
# so the migrator retries that first login until the database answers, before it applies anything.
#
# Usage: infra/migrate-sql.sh [resource-group] [environment]
set -euo pipefail

RG="${1:-rg-lantern-dev}"
ENV_NAME="${2:-uat}"
SERVER="sql-lantern-${ENV_NAME}"
IDENTITY="id-lantern-${ENV_NAME}"
PARAMS_FILE="$(dirname "$0")/params/lantern.${ENV_NAME}.bicepparam"
DATABASE=$(sed -n "/^param sql = {/,/^}/s/^  database: '\(.*\)'/\1/p" "$PARAMS_FILE")

if ! host=$(az sql server show -g "$RG" -n "$SERVER" --query fullyQualifiedDomainName -o tsv 2>/dev/null); then
  echo "SQL server ${SERVER} does not exist yet; nothing to migrate."
  exit 0
fi
if [ -n "${GITHUB_ACTIONS:-}" ]; then
  echo "::add-mask::${host}"
fi
if ! az sql db show -g "$RG" -s "$SERVER" -n "$DATABASE" -o none 2>/dev/null; then
  echo "Database ${DATABASE} does not exist yet; nothing to migrate."
  exit 0
fi

ip=$(curl --silent --fail https://api.ipify.org)
rule="migrate-${GITHUB_RUN_ID:-local}"
az sql server firewall-rule create -g "$RG" -s "$SERVER" -n "$rule" --start-ip-address "$ip" --end-ip-address "$ip" -o none
trap 'az sql server firewall-rule delete -g "$RG" -s "$SERVER" -n "$rule" -o none' EXIT

export Sql__ConnectionString="Server=tcp:${host},1433;Database=${DATABASE};Authentication=Active Directory Default;Encrypt=True;Connection Timeout=60"
export Sql__AppIdentityName="$IDENTITY"
Sql__AppIdentityClientId=$(az identity show -g "$RG" -n "$IDENTITY" --query clientId -o tsv)
export Sql__AppIdentityClientId
dotnet run --project "$(dirname "$0")/../apps/lantern-api/Lantern.Migrator" -c Release
