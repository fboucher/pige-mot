# Backups and Restore

Pige-Mot stores all game progress for `simple-user` in PostgreSQL (`db-data` volume) and puzzle images in the `images` volume. The `backup` service defined in `compose.backup.yaml` automatically backs up both on a schedule.

> **Important:** The `keys` volume (session signing keys, when present) is intentionally **not** backed up.

## 1. Setup

### Choose a backup directory on a different disk

`BACKUP_DIR` is **required** and **must be on a different physical disk** (or network mount / external drive) than Docker's live data directory (`/var/lib/docker`). If both live on the same disk, a disk failure loses both the live data and the backups.

Check which filesystem holds Docker's live data and your chosen backup directory:

```bash
df -P /var/lib/docker /mnt/backups/pige-mot
```

Compare the `Filesystem` (first column) and `Mounted on` (last column). They must be different block devices (for example, `/dev/nvme0n1p2` vs `/dev/sda1`, or a local disk vs an NFS/SMB mount). You can also verify physical disks with:

```bash
lsblk -o NAME,SIZE,TYPE,MOUNTPOINTS
```

Create the directory before starting the stack:

```bash
mkdir -p /mnt/backups/pige-mot
```

### Configure `.env`

Add the backup settings to `.env`:

```dotenv
# Required: host directory for backups (must be on a different disk than Docker volumes).
BACKUP_DIR=/mnt/backups/pige-mot

# Optional: timezone and cron schedule (default: daily at 03:00 America/Montreal).
TZ=America/Montreal
BACKUP_SCHEDULE=0 3 * * *

# Optional: days to keep old backups (default: 30).
BACKUP_RETENTION_DAYS=30

# Optional: mark container unhealthy if last successful backup is older than this many hours (default: 26).
BACKUP_MAX_AGE_HOURS=26

# Optional: webhook URL to receive an HTTP POST when a backup fails (e.g. ntfy, Healthchecks, Discord/Slack bridge).
BACKUP_ALERT_URL=
```

If `BACKUP_DIR` is missing or empty, Docker Compose refuses to start with an error.

### Start the stack with backups enabled

```bash
docker compose -f compose.yaml -f compose.backup.yaml up -d --build
```

The `backup` service:
- Uses PostgreSQL 18 `pg_dump` to match the `db` server and dumps the entire `pigemot` database (without hardcoding table names).
- Dumps the database **first**, then archives `/data/images` (mounted read-only) so every image referenced by the database is present in the archive.
- Writes to a hidden temporary directory (`.tmp-pigemot-backup-*`), verifies both `db.dump` (`pg_restore --list`) and `images.tar.gz` (`tar -tzf`), and atomically renames it to `pigemot-backup-YYYYMMDDTHHMMSSZ`.
- Publishes no ports and never prints passwords in logs.
- Deletes backups older than `BACKUP_RETENTION_DAYS` **only after** a new backup succeeds, never deletes the newest good backup, and never touches files it did not create.

## 2. Monitoring and Failure Alerts

Failures are surfaced in three ways:

1. **Container logs**: Every run and any failure is logged with a timestamp:
   ```bash
   docker compose -f compose.yaml -f compose.backup.yaml logs backup
   ```
2. **Container healthcheck**: The `backup` container becomes `unhealthy` if the last successful backup is older than `BACKUP_MAX_AGE_HOURS` (default `26` hours), or if a backup fails before any successful backup exists:
   ```bash
   docker compose -f compose.yaml -f compose.backup.yaml ps backup
   ```
3. **Optional webhook (`BACKUP_ALERT_URL`)**: When set, the script sends an HTTP `POST` with a plain-text failure summary (without secrets). The `backup` service attaches to both `backend` (to reach PostgreSQL) and `frontend` (for outbound internet access).

## 3. Manual Backup

Run a backup immediately at any time while the stack is running:

```bash
docker compose -f compose.yaml -f compose.backup.yaml exec backup backup-now
```

Check the created folder in `BACKUP_DIR`:

```bash
ls -la "$BACKUP_DIR"
```

Each completed backup directory contains:
- `db.dump` — PostgreSQL 18 custom-format database dump
- `images.tar.gz` — compressed archive of `/data/images`
- `metadata.txt` — UTC timestamp, database name, and `pg_dump` version

## 4. Restore

Use `backup/restore.sh` with the path to a completed backup directory:

```bash
./backup/restore.sh /mnt/backups/pige-mot/pigemot-backup-YYYYMMDDTHHMMSSZ
```

What the script does:
1. Validates `images.tar.gz` before stopping anything.
2. Prints the Compose project name, database name (`pigemot`), images volume, and backup path, then **stops and asks you to type `pigemot` to confirm**.
3. Stops all services in the Compose project so `app`, `dab`, and any migration service are not running.
4. Starts **only** `db` and waits for it to be healthy.
5. Validates `db.dump` with PostgreSQL 18 `pg_restore --list`.
6. Terminates any active connections, drops and recreates an empty `pigemot` database, and restores `db.dump` into it before `app`, `dab`, or any migrations run against it (works whether the schema comes from `db/init` or `db/migrations`).
7. Replaces the contents of the `images` volume and restores ownership to the app user (`APP_UID`, `1654:1654` by default) so the app can continue reading and writing images.
8. Starts all services back up and waits until they are healthy.

## 5. Testing a Restore Safely

You should periodically test restoring a backup into an **isolated** Compose project so you never touch live data:

1. Clone the repository into a separate temporary folder (do not run this in your production folder).
2. Create a `.env` file with a distinct project name and port:
   ```dotenv
   COMPOSE_PROJECT_NAME=pigemot-restore-test
   POSTGRES_PASSWORD=TestRestorePassword123
   APP_PORT=8091
   BACKUP_DIR=/mnt/backups/pige-mot
   ```
3. Verify the isolated project name before running any Docker command:
   ```bash
   docker compose -f compose.yaml -f compose.backup.yaml config | head -n 5
   ```
   Confirm the first line is `name: pigemot-restore-test`.
4. Run the restore script against the backup you want to verify:
   ```bash
   ./backup/restore.sh /mnt/backups/pige-mot/pigemot-backup-YYYYMMDDTHHMMSSZ
   ```
5. Open `http://localhost:8091` and verify the app loads and shows the expected data, and check the images volume:
   ```bash
   docker compose -f compose.yaml -f compose.backup.yaml exec app ls -la /data/images
   ```
6. Clean up the test project and its volumes when done:
   ```bash
   docker compose -f compose.yaml -f compose.backup.yaml down -v
   ```
