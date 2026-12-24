# Pige-Mot

A French "4 Pics 1 Word" web game. See [SPEC.md](SPEC.md) for what it does and why.

## Run it

You need Docker with Compose.

1. Copy the example settings, then set a password in `.env`:

   ```bash
   cp .env.example .env
   ```

2. Start everything:

   ```bash
   docker compose up --build
   ```

3. Open <http://localhost:8080>. The welcome message comes from the database.

## How it fits together

| Service | Role | Reachable from |
| --- | --- | --- |
| `app` | Blazor Web App (`src/PigeMot.Web`) | Your machine, on `APP_PORT` |
| `dab` | Data API Builder, configured in `dab/dab-config.json` | Docker network only |
| `db` | PostgreSQL, first set up by `db/init/*.sql` | Docker network only |

Data lives in two named volumes: `db-data` (database) and `images` (puzzle images, mounted at `/data/images`). They survive `docker compose down` and rebuilds. `docker compose down -v` deletes them, along with all progress.

The scripts in `db/init` run only when the database volume is empty.
