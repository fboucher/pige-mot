#!/bin/sh
set -eu

BACKUP_ROOT="${BACKUP_ROOT:-/backups}"
MAX_AGE_HOURS="${BACKUP_MAX_AGE_HOURS:-26}"
STATE_LAST_SUCCESS="${BACKUP_ROOT}/.last-success"
STATE_LAST_FAILURE="${BACKUP_ROOT}/.last-failure"
START_TIME_FILE="/tmp/backup-start-time"

case "$MAX_AGE_HOURS" in
    ''|*[!0-9]*)
        echo "UNHEALTHY: BACKUP_MAX_AGE_HOURS must be a non-negative integer" >&2
        exit 1
        ;;
esac

if ! pgrep crond >/dev/null 2>&1; then
    echo "UNHEALTHY: crond is not running" >&2
    exit 1
fi

now="$(date +%s)"
max_age_sec=$(( MAX_AGE_HOURS * 3600 ))

if [ -f "$STATE_LAST_SUCCESS" ]; then
    last_success="$(cat "$STATE_LAST_SUCCESS" 2>/dev/null || true)"
    case "$last_success" in
        ''|*[!0-9]*)
            echo "UNHEALTHY: invalid last-success timestamp" >&2
            exit 1
            ;;
    esac
    age=$(( now - last_success ))
    if [ "$age" -gt "$max_age_sec" ]; then
        echo "UNHEALTHY: last successful backup was ${age}s ago (limit: ${max_age_sec}s)" >&2
        exit 1
    fi
    exit 0
fi

if [ -f "$STATE_LAST_FAILURE" ]; then
    echo "UNHEALTHY: backup failed and no successful backup has been recorded" >&2
    exit 1
fi

if [ -f "$START_TIME_FILE" ]; then
    start_time="$(cat "$START_TIME_FILE" 2>/dev/null || true)"
    case "$start_time" in
        ''|*[!0-9]*)
            echo "UNHEALTHY: invalid start-time timestamp" >&2
            exit 1
            ;;
    esac
    age=$(( now - start_time ))
    if [ "$age" -gt "$max_age_sec" ]; then
        echo "UNHEALTHY: no successful backup within ${MAX_AGE_HOURS}h of startup" >&2
        exit 1
    fi
    exit 0
fi

echo "UNHEALTHY: no backup status available" >&2
exit 1
