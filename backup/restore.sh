#!/usr/bin/env bash
set -euo pipefail

usage() {
    cat <<'EOF'
Usage: ./backup/restore.sh <backup-directory>

Restores a Pige-Mot backup (PostgreSQL database and images volume) into the
Docker Compose project configured in the current repository.

Options:
  -h, --help    Show this help message
EOF
}

if [ "${1:-}" = "-h" ] || [ "${1:-}" = "--help" ]; then
    usage
    exit 0
fi

if [ "$#" -ne 1 ]; then
    usage >&2
    exit 1
fi

BACKUP_PATH="$1"
DB_DUMP="${BACKUP_PATH}/db.dump"
IMAGES_ARCHIVE="${BACKUP_PATH}/images.tar.gz"

if [ ! -d "$BACKUP_PATH" ]; then
    echo "ERROR: Backup directory not found: ${BACKUP_PATH}" >&2
    exit 1
fi

if [ ! -r "$DB_DUMP" ]; then
    echo "ERROR: Database dump not found or not readable: ${DB_DUMP}" >&2
    exit 1
fi

if [ ! -r "$IMAGES_ARCHIVE" ]; then
    echo "ERROR: Images archive not found or not readable: ${IMAGES_ARCHIVE}" >&2
    exit 1
fi

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "${SCRIPT_DIR}/.." && pwd)"
cd "$REPO_ROOT"

COMPOSE_ARGS=(-f compose.yaml)
if [ -f compose.backup.yaml ]; then
    COMPOSE_ARGS+=(-f compose.backup.yaml)
fi

PROJECT_NAME="$(docker compose "${COMPOSE_ARGS[@]}" config 2>/dev/null | awk '/^name:/ {print $2; exit}')"
if [ -z "$PROJECT_NAME" ]; then
    echo "ERROR: Could not determine Docker Compose project name (check .env and compose files)" >&2
    exit 1
fi

DB_NAME="pigemot"
DB_USER="pigemot"
IMAGES_VOLUME="${PROJECT_NAME}_images"

echo "Validating images archive..."
if ! tar -tzf "$IMAGES_ARCHIVE" >/dev/null 2>&1; then
    echo "ERROR: Images archive is corrupt or unreadable: ${IMAGES_ARCHIVE}" >&2
    exit 1
fi

cat <<EOF

WARNING: This restore will permanently REPLACE live data:
  Compose project : ${PROJECT_NAME}
  Database        : ${DB_NAME}
  Images volume   : ${IMAGES_VOLUME}
  Backup source   : ${BACKUP_PATH}

All running services in '${PROJECT_NAME}' will be stopped during the restore.
EOF

printf "Type the database name (%s) to continue: " "$DB_NAME"
read -r confirmation
if [ "$confirmation" != "$DB_NAME" ]; then
    echo "Restore cancelled."
    exit 1
fi

echo "Stopping services in project '${PROJECT_NAME}'..."
docker compose "${COMPOSE_ARGS[@]}" stop

echo "Starting PostgreSQL ('db') only and waiting for it to be healthy..."
docker compose "${COMPOSE_ARGS[@]}" up -d --wait db

echo "Validating database dump with PostgreSQL 18 pg_restore..."
if ! docker compose "${COMPOSE_ARGS[@]}" exec -T db pg_restore --list < "$DB_DUMP" >/dev/null 2>&1; then
    echo "ERROR: Database dump is corrupt or unreadable: ${DB_DUMP}" >&2
    exit 1
fi

echo "Recreating empty database '${DB_NAME}'..."
docker compose "${COMPOSE_ARGS[@]}" exec -T db psql -v ON_ERROR_STOP=1 -U "$DB_USER" -d postgres <<SQL
SELECT pg_terminate_backend(pid)
FROM pg_stat_activity
WHERE datname = '${DB_NAME}' AND pid <> pg_backend_pid();
DROP DATABASE IF EXISTS ${DB_NAME};
CREATE DATABASE ${DB_NAME} OWNER ${DB_USER};
SQL

echo "Restoring database '${DB_NAME}'..."
docker compose "${COMPOSE_ARGS[@]}" exec -T db \
    pg_restore -U "$DB_USER" -d "$DB_NAME" --no-owner --no-privileges --exit-on-error --single-transaction \
    < "$DB_DUMP"

echo "Ensuring '${IMAGES_VOLUME}' volume exists..."
docker compose "${COMPOSE_ARGS[@]}" create app >/dev/null

# Determine the app user's UID:GID so the app can read and write restored images.
APP_OWNER="${IMAGES_OWNER:-}"
if [ -z "$APP_OWNER" ]; then
    APP_IMAGE="$(docker compose "${COMPOSE_ARGS[@]}" images -q app 2>/dev/null | head -n 1 || true)"
    if [ -n "$APP_OWNER" ]; then
        :
    elif [ -n "$APP_IMAGE" ]; then
        APP_UID_VAL="$(docker image inspect "$APP_IMAGE" --format '{{range .Config.Env}}{{println .}}{{end}}' 2>/dev/null | awk -F= '$1 == "APP_UID" {print $2; exit}')"
        if [ -n "$APP_UID_VAL" ]; then
            APP_OWNER="${APP_UID_VAL}:${APP_UID_VAL}"
        fi
    fi
fi
APP_OWNER="${APP_OWNER:-1654:1654}"

echo "Restoring images volume '${IMAGES_VOLUME}' (owner ${APP_OWNER})..."
docker run --rm -i \
    -v "${IMAGES_VOLUME}:/data/images" \
    postgres:18-alpine \
    sh -eu -c 'find /data/images -mindepth 1 -delete && tar -xzf - -C /data/images && chown -R "$1" /data/images' \
    _ "$APP_OWNER" \
    < "$IMAGES_ARCHIVE"

echo "Starting all services in project '${PROJECT_NAME}'..."
docker compose "${COMPOSE_ARGS[@]}" up -d --wait

echo "Restore complete."
