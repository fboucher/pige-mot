#!/bin/sh
# Applies the migrations to a throwaway PostgreSQL, then runs the tests of this directory.
set -eu
cd "$(dirname "$0")/.."
name="pige-mot-dbtest-$$"
docker run -d --rm --name "$name" -e POSTGRES_PASSWORD=test postgres:18-alpine >/dev/null
trap 'docker stop "$name" >/dev/null' EXIT
# Over TCP, because the server first starts without it while it creates the database.
tries=0
until docker exec "$name" pg_isready -q -h 127.0.0.1 -U postgres; do
  tries=$((tries + 1))
  [ "$tries" -lt 60 ] || { echo "PostgreSQL did not start" >&2; exit 1; }
  sleep 1
done
for file in migrations/*.sql tests/*.sql; do
  docker exec -i "$name" psql -v ON_ERROR_STOP=1 -q -o /dev/null -U postgres < "$file" || { echo "Failed: $file" >&2; exit 1; }
done
echo "Database tests passed"
