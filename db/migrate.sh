#!/bin/sh
# Applies the scripts of /migrations that this database has not seen yet, in name order.
# Each script runs in one transaction together with the row that records it.
set -eu

export PGOPTIONS='--client-min-messages=warning'

psql -v ON_ERROR_STOP=1 -q -c \
  'CREATE TABLE IF NOT EXISTS schema_migrations (name text PRIMARY KEY, applied_at timestamptz NOT NULL DEFAULT now())'

for file in /migrations/*.sql; do
  name=$(basename "$file")
  applied=$(psql -v ON_ERROR_STOP=1 -tA -v name="$name" <<'SQL'
SELECT 1 FROM schema_migrations WHERE name = :'name';
SQL
)
  if [ -n "$applied" ]; then
    continue
  fi
  echo "Applying $name"
  { cat "$file"; echo; echo "INSERT INTO schema_migrations (name) VALUES (:'name');"; } |
    psql -v ON_ERROR_STOP=1 -q -1 -v name="$name" -f -
done
echo "Database is up to date"
