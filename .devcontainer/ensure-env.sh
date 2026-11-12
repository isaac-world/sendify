#!/bin/sh
# Copy .env.example to .env when .env is missing, then fill empty local-dev
# values. Existing non-empty values are left in place. The three 32-byte keys
# are generated only when they are missing or empty.
set -eu

ROOT=$(CDPATH= cd -- "$(dirname "$0")/.." && pwd)
# shellcheck source=env-lib.sh
. "$ROOT/.devcontainer/env-lib.sh"

ENV_FILE=${SENDIFY_ENV_FILE:-$ROOT/.env}
EXAMPLE_FILE=${SENDIFY_ENV_EXAMPLE:-$ROOT/.env.example}

generate_key() {
  if ! command -v openssl >/dev/null 2>&1; then
    echo "openssl is required to generate a 32-byte key." >&2
    return 1
  fi
  generated=$(openssl rand -base64 32 | tr -d '\n')
  nbytes=$(printf '%s' "$generated" | base64 -d | wc -c | tr -d ' ')
  if [ "$nbytes" -ne 32 ]; then
    echo "openssl produced a key of ${nbytes} bytes; expected 32." >&2
    return 1
  fi
  printf '%s' "$generated"
}

ensure_key() {
  file=$1
  key=$2
  current=$(env_get "$key" "$file")
  if [ -n "$current" ]; then
    return 0
  fi
  generated=$(generate_key)
  set_if_empty "$file" "$key" "$generated"
  echo "Generated ${key} because it was empty."
}

if [ ! -f "$ENV_FILE" ]; then
  if [ ! -f "$EXAMPLE_FILE" ]; then
    echo "Cannot create ${ENV_FILE}: ${EXAMPLE_FILE} is missing." >&2
    exit 1
  fi
  cp "$EXAMPLE_FILE" "$ENV_FILE"
  echo "Created ${ENV_FILE} from ${EXAMPLE_FILE}."
fi

set_if_empty "$ENV_FILE" POSTGRES_USER sendify
set_if_empty "$ENV_FILE" POSTGRES_PASSWORD sendify
set_if_empty "$ENV_FILE" POSTGRES_DB sendify
set_if_empty "$ENV_FILE" POSTGRES_PORT 5432
set_if_empty "$ENV_FILE" API_PORT 8080
set_if_empty "$ENV_FILE" ASPNETCORE_ENVIRONMENT Development
set_if_empty "$ENV_FILE" DOTNET_ENVIRONMENT Development
set_if_empty "$ENV_FILE" PGADMIN_DEFAULT_EMAIL dev@localhost
set_if_empty "$ENV_FILE" PGADMIN_DEFAULT_PASSWORD sendify
set_if_empty "$ENV_FILE" PGADMIN_PORT 5050

db_user=$(env_get POSTGRES_USER "$ENV_FILE")
db_password=$(env_get POSTGRES_PASSWORD "$ENV_FILE")
db_name=$(env_get POSTGRES_DB "$ENV_FILE")
db_port=$(env_get POSTGRES_PORT "$ENV_FILE")
db_user=${db_user:-sendify}
db_password=${db_password:-sendify}
db_name=${db_name:-sendify}
db_port=${db_port:-5432}
host_connection="Host=localhost;Port=${db_port};Database=${db_name};Username=${db_user};Password=${db_password}"
set_if_empty "$ENV_FILE" ConnectionStrings__Default "$host_connection"

ensure_key "$ENV_FILE" SENDIFY_PHONE_ENCRYPTION_KEY
ensure_key "$ENV_FILE" SENDIFY_PHONE_LOOKUP_KEY
ensure_key "$ENV_FILE" SENDIFY_JWT_SIGNING_KEY

chmod 600 "$ENV_FILE"
echo "Local env file is ready at ${ENV_FILE}."
