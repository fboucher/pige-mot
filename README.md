# Pige-Mot

A French "4 Pics 1 Word" web game. See [SPEC.md](SPEC.md) for what it does and why.

## Run it

You need Docker with Compose.

1. Copy the example settings, then set the passwords in `.env`:

   ```bash
   cp .env.example .env
   ```

   To try the game right away, also set `DEMO_PUZZLES=true`. An empty game then gets a few demo words.

2. Start everything:

   ```bash
   docker compose up --build
   ```

3. Open <http://localhost:8080> and sign in with `ADMIN_USERNAME` and `ADMIN_PASSWORD`.

Players register with Google, or the admin creates them in **Utilisateurs**. Words have a number, and each player gets them in their own random order: they solve one to get the next.

The admin adds words in **Mots**, with help from **Idées**. With both API keys, the [robot](docs/generator.md) also adds them by itself. A warning appears when a player is close to running out.

Other guides: [deploy](docs/deploy.md), [release](docs/release.md), [backups](docs/backup.md), [Google sign-in](docs/google.md), [puzzle suggestions](docs/suggestions.md), [photo search](docs/photos.md), [puzzle robot](docs/generator.md), [moving puzzles](docs/bank.md).

## How it fits together

| Service | Role | Reachable from |
| --- | --- | --- |
| `app` | Blazor Web App (`src/PigeMot.Web`) | Your machine, on `APP_PORT` |
| `dab` | Data API Builder, configured in `dab/dab-config.json` | Docker network only |
| `migrate` | Applies the new scripts of `db/migrations`, then stops | Docker network only |
| `db` | PostgreSQL | Docker network only |

Data lives in three named volumes. They survive `docker compose down` and rebuilds. `docker compose down -v` deletes them, along with all progress.

| Volume | Content |
| --- | --- |
| `db-data` | Database: accounts, words, progress and coins |
| `images` | Puzzle images |
| `keys` | Keys that sign the session cookies. Without them, everyone has to sign in again. |

## Change the database

Add a numbered script to `db/migrations`. It runs once on each database, at the next `docker compose up --build`. Never edit a script that has already run. If the app needs a new table, add it to `dab/dab-config.json` too.

The **Statistiques** page shows how the players and the words are doing, admin accounts left out. The calculations are views of the database.

## Run the tests

With the .NET 11 SDK:

```bash
dotnet test
```

The database has its own tests, which need Docker:

```bash
./db/tests/run.sh
```

## Word list

The words of **Idées** come from [Lexique 3.83](https://www.lexique.org/), under the CC BY-SA 4.0 license. See [tools/wordlist](tools/wordlist/README.md).

## Demo pictures

The pictures in `src/PigeMot.Web/Demo` are drawn with [Noto Emoji](https://github.com/googlefonts/noto-emoji) by Google. They and the admin's uploads are resized with [SkiaSharp](https://github.com/mono/SkiaSharp) (MIT).
