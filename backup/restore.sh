#!/bin/sh
# Replaces the live database and images with those of one backup. See docs/backup.md.
set -eu

BACKUP_ROOT="${BACKUP_ROOT:-/backups}"
IMAGES_DIR="${IMAGES_DIR:-/data/images}"
# User of the app image, which must be able to read and write the restored images.
IMAGES_OWNER="${IMAGES_OWNER:-1654:1654}"
DB_NAME="${PGDATABASE:-pigemot}"
NEW_DB="${DB_NAME}_restore"

fail() {
    echo "ERROR: $*" >&2
    exit 1
}

if [ "$#" -ne 1 ]; then
    echo "Usage: docker compose run --rm restore <backup name>"
    echo "Backups:"
    for dir in "$BACKUP_ROOT"/pigemot-backup-*; do
        [ -d "$dir" ] && echo "  $(basename "$dir")"
    done
    exit 1
fi

# Also accepts the path of the backup on the server.
source_dir="${BACKUP_ROOT}/$(basename "$1")"
dump="${source_dir}/db.dump"
images="${source_dir}/images.tar.gz"

[ -r "$dump" ] || fail "Database dump not found or not readable: ${dump}"
[ -r "$images" ] || fail "Images archive not found or not readable: ${images}"
pg_restore --list "$dump" >/dev/null || fail "Database dump is corrupt: ${dump}"
tar -tzf "$images" >/dev/null || fail "Images archive is corrupt: ${images}"

# A running service has a name on the Docker network.
for service in app dab; do
    if getent hosts "$service" >/dev/null; then
        fail "'${service}' is running. Stop the game first: docker compose stop app dab backup"
    fi
done

cat <<EOF

WARNING: this permanently REPLACES live data:
  Compose project : ${PROJECT_NAME:-unknown}
  Database        : ${DB_NAME}, and all puzzle images
  Backup          : $(basename "$source_dir")

EOF
printf 'Type the database name (%s) to continue: ' "$DB_NAME"
read -r confirmation || confirmation=""
[ "$confirmation" = "$DB_NAME" ] || fail "Restore cancelled. Nothing was changed."

# The live database is replaced only after the whole dump has been restored next to it.
echo "Restoring the database..."
export PGOPTIONS='--client-min-messages=warning'
psql -v ON_ERROR_STOP=1 -q -d postgres \
    -c "DROP DATABASE IF EXISTS ${NEW_DB} WITH (FORCE)" \
    -c "CREATE DATABASE ${NEW_DB}"
pg_restore -d "$NEW_DB" --no-owner --no-privileges --exit-on-error --single-transaction "$dump"
psql -v ON_ERROR_STOP=1 -q -d postgres \
    -c "DROP DATABASE IF EXISTS ${DB_NAME} WITH (FORCE)" \
    -c "ALTER DATABASE ${NEW_DB} RENAME TO ${DB_NAME}"

echo "Restoring the images..."
find "$IMAGES_DIR" -mindepth 1 -delete
tar -xzf "$images" -C "$IMAGES_DIR"
chown -R "$IMAGES_OWNER" "$IMAGES_DIR"

echo "Restore complete. Start the game again: docker compose up -d"
