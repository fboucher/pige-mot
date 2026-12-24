#!/bin/sh
set -eu

BACKUP_ROOT="${BACKUP_ROOT:-/backups}"
IMAGES_DIR="${IMAGES_DIR:-/data/images}"
RETENTION_DAYS="${BACKUP_RETENTION_DAYS:-30}"
PGHOST="${PGHOST:-db}"
PGPORT="${PGPORT:-5432}"
PGDATABASE="${PGDATABASE:-pigemot}"
PGUSER="${PGUSER:-pigemot}"
ALERT_URL="${BACKUP_ALERT_URL:-}"

STATE_LAST_SUCCESS="${BACKUP_ROOT}/.last-success"
STATE_LAST_FAILURE="${BACKUP_ROOT}/.last-failure"
LOCK_DIR="${BACKUP_ROOT}/.backup.lock"

TMP_DIR=""
LOCK_ACQUIRED=0

log() {
    printf '%s [backup] %s\n' "$(date -u +%Y-%m-%dT%H:%M:%SZ)" "$*"
}

log_error() {
    printf '%s [backup] ERROR: %s\n' "$(date -u +%Y-%m-%dT%H:%M:%SZ)" "$*" >&2
}

cleanup() {
    if [ -n "$TMP_DIR" ] && [ -d "$TMP_DIR" ]; then
        rm -rf "$TMP_DIR"
    fi
    if [ "$LOCK_ACQUIRED" -eq 1 ] && [ -d "$LOCK_DIR" ]; then
        rmdir "$LOCK_DIR" 2>/dev/null || true
    fi
}

trap cleanup EXIT INT TERM

record_timestamp() {
    target="$1"
    tmp_file="${target}.tmp.$$"
    if date +%s > "$tmp_file" 2>/dev/null; then
        mv "$tmp_file" "$target" 2>/dev/null || rm -f "$tmp_file"
    fi
}

send_alert() {
    reason="$1"
    if [ -z "$ALERT_URL" ]; then
        return 0
    fi
    msg="Pige-Mot backup failed at $(date -u +%Y-%m-%dT%H:%M:%SZ): ${reason}"
    if ! curl -fsS --max-time 15 -X POST -H "Content-Type: text/plain" --data-binary "$msg" "$ALERT_URL" >/dev/null 2>&1; then
        log_error "Failed to send backup failure alert to BACKUP_ALERT_URL"
    fi
}

fail() {
    reason="$1"
    log_error "$reason"
    record_timestamp "$STATE_LAST_FAILURE"
    send_alert "$reason"
    exit 1
}

# Pre-flight checks.
if [ ! -d "$BACKUP_ROOT" ] || [ ! -w "$BACKUP_ROOT" ]; then
    fail "Backup directory '${BACKUP_ROOT}' does not exist or is not writable"
fi

if [ ! -d "$IMAGES_DIR" ] || [ ! -r "$IMAGES_DIR" ]; then
    fail "Images directory '${IMAGES_DIR}' does not exist or is not readable"
fi

case "$RETENTION_DAYS" in
    ''|*[!0-9]*)
        fail "BACKUP_RETENTION_DAYS must be a non-negative integer (got '${RETENTION_DAYS}')"
        ;;
esac

if ! mkdir "$LOCK_DIR" 2>/dev/null; then
    fail "Another backup appears to be running (lock '${LOCK_DIR}' exists)"
fi
LOCK_ACQUIRED=1

ts="$(date -u +%Y%m%dT%H%M%SZ)"
final_dir="${BACKUP_ROOT}/pigemot-backup-${ts}"
if [ -e "$final_dir" ]; then
    sleep 1
    ts="$(date -u +%Y%m%dT%H%M%SZ)"
    final_dir="${BACKUP_ROOT}/pigemot-backup-${ts}"
fi

TMP_DIR="${BACKUP_ROOT}/.tmp-pigemot-backup-${ts}-$$"
if ! mkdir -p "$TMP_DIR"; then
    fail "Could not create temporary backup directory '${TMP_DIR}'"
fi

log "Starting backup '${ts}' (database='${PGDATABASE}')"

# 1. Dump PostgreSQL database first so any referenced image exists in the subsequent image archive.
if ! pg_dump -h "$PGHOST" -p "$PGPORT" -U "$PGUSER" -d "$PGDATABASE" --format=custom --file="${TMP_DIR}/db.dump"; then
    fail "pg_dump failed for database '${PGDATABASE}' on host '${PGHOST}'"
fi

# 2. Archive images volume.
if ! tar -czf "${TMP_DIR}/images.tar.gz" -C "$IMAGES_DIR" .; then
    fail "tar failed while archiving images from '${IMAGES_DIR}'"
fi

# 3. Verify both archives are readable before promoting the backup.
if ! pg_restore --list "${TMP_DIR}/db.dump" >/dev/null 2>&1; then
    fail "Database archive verification failed (pg_restore --list)"
fi

if ! tar -tzf "${TMP_DIR}/images.tar.gz" >/dev/null 2>&1; then
    fail "Images archive verification failed (tar -tzf)"
fi

{
    printf 'timestamp_utc=%s\n' "$ts"
    printf 'database=%s\n' "$PGDATABASE"
    printf 'pg_dump_version=%s\n' "$(pg_dump --version)"
} > "${TMP_DIR}/metadata.txt"

# 4. Atomically rename temporary directory to final backup name.
if ! mv "$TMP_DIR" "$final_dir"; then
    fail "Failed to rename temporary backup directory to '${final_dir}'"
fi
TMP_DIR=""

record_timestamp "$STATE_LAST_SUCCESS"
rm -f "$STATE_LAST_FAILURE"

log "Backup completed and verified: $(basename "$final_dir")"

# 5. Prune expired backups ONLY after a new backup has succeeded.
#    Never delete the newest good backup or any file/directory not created by this script.
newest=""
for entry in "${BACKUP_ROOT}"/pigemot-backup-[0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9]T[0-9][0-9][0-9][0-9][0-9][0-9]Z; do
    [ -d "$entry" ] || continue
    newest="$entry"
done

now_epoch="$(date +%s)"
cutoff_epoch=$(( now_epoch - RETENTION_DAYS * 86400 ))

for entry in "${BACKUP_ROOT}"/pigemot-backup-[0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9]T[0-9][0-9][0-9][0-9][0-9][0-9]Z; do
    [ -d "$entry" ] || continue
    if [ "$entry" = "$newest" ] || [ "$entry" = "$final_dir" ]; then
        continue
    fi
    base="$(basename "$entry")"
    dir_ts="${base#pigemot-backup-}"
    dir_epoch="$(date -u -D "%Y%m%dT%H%M%SZ" -d "$dir_ts" +%s 2>/dev/null || true)"
    if [ -z "$dir_epoch" ]; then
        continue
    fi
    if [ "$dir_epoch" -lt "$cutoff_epoch" ]; then
        log "Removing expired backup: ${base}"
        rm -rf "$entry"
    fi
done
