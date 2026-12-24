#!/bin/sh
set -eu

TZ_VALUE="${TZ:-America/Montreal}"
SCHEDULE="${BACKUP_SCHEDULE:-0 3 * * *}"
RETENTION_DAYS="${BACKUP_RETENTION_DAYS:-30}"
MAX_AGE_HOURS="${BACKUP_MAX_AGE_HOURS:-26}"

# Record container start time for healthcheck grace period before first scheduled run.
date +%s > /tmp/backup-start-time

# Validate that BACKUP_SCHEDULE has 5 cron fields (disable globbing for '*').
set -f
# shellcheck disable=SC2086
set -- $SCHEDULE
set +f
if [ "$#" -ne 5 ]; then
    echo "ERROR: BACKUP_SCHEDULE must be a 5-field cron expression (got: '$SCHEDULE')" >&2
    exit 1
fi

printf '%s /usr/local/bin/backup.sh\n' "$SCHEDULE" > /etc/crontabs/root

echo "Starting Pige-Mot backup scheduler (schedule='$SCHEDULE', tz='$TZ_VALUE', retention=${RETENTION_DAYS}d, max_age=${MAX_AGE_HOURS}h)"

exec crond -f -l 8
