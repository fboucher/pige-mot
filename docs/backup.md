# Backups and Restore

Pige-Mot stores all game progress for `simple-user` in PostgreSQL (`db-data` volume) and puzzle images in the `images` volume. The `backup` service of the [server files](../deploy) automatically backs up both on a schedule.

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

The backups start with the game: see [deploy.md](deploy.md). Run the commands below in the directory of `compose.yaml` on the server.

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
   docker compose logs backup
   ```
2. **Container healthcheck**: The `backup` container becomes `unhealthy` if the last successful backup is older than `BACKUP_MAX_AGE_HOURS` (default `26` hours), or if a backup fails before any successful backup exists:
   ```bash
   docker compose ps backup
   ```
3. **Optional webhook (`BACKUP_ALERT_URL`)**: When set, the script sends an HTTP `POST` with a plain-text failure summary (without secrets). The `backup` service attaches to both `backend` (to reach PostgreSQL) and `frontend` (for outbound internet access).

## 3. Manual Backup

Run a backup immediately at any time while the stack is running:

```bash
docker compose exec backup backup-now
```

Check the created folder in `BACKUP_DIR`:

```bash
ls -la /mnt/backups/pige-mot
```

Each completed backup directory contains:
- `db.dump` — PostgreSQL 18 custom-format database dump
- `images.tar.gz` — compressed archive of `/data/images`
- `metadata.txt` — UTC timestamp, database name, and `pg_dump` version

## 4. Restore

Stop everything that uses the database or the images:

```bash
docker compose stop app dab backup
```

List the backups:

```bash
docker compose run --rm restore
```

Restore one of them. The command checks both files, then **asks you to type `pigemot` to confirm**:

```bash
docker compose run --rm restore pigemot-backup-YYYYMMDDTHHMMSSZ
```

Start the game again. Database scripts newer than the backup run by themselves:

```bash
docker compose up -d
```

The restore:
- Refuses to run while `app` or `dab` is running.
- Restores the dump into a new database first, and replaces the live one only if that worked.
- Replaces the contents of the `images` volume and gives them to the app user (`1654:1654`).

## 5. Test a restore safely

Test a backup from time to time in a **separate** Compose project. `-p` gives it its own volumes, so the live data is not touched. Do not start the whole test project: it would compete with the live game for its port or its Traefik router.

1. Restore into the test project. Before you confirm, check that the message says `Compose project : pigemot-restore-test`:
   ```bash
   docker compose -p pigemot-restore-test run --rm restore pigemot-backup-YYYYMMDDTHHMMSSZ
   ```
2. Check the scripts that the database has seen, and the images:
   ```bash
   docker compose -p pigemot-restore-test exec db psql -U pigemot -c 'SELECT * FROM schema_migrations'
   ```
   ```bash
   docker compose -p pigemot-restore-test run --rm --entrypoint ls restore -la /data/images
   ```
3. Delete the test project and its volumes. Keep the `-p` part: without it, this command deletes the live data.
   ```bash
   docker compose -p pigemot-restore-test down -v
   ```
