# Pige-Mot

A French "4 Pics 1 Word" web game, built mainly for one player (a simple-user). He lost all his progress in the original game when he changed tablets, so progress must live on the server. Ease of use comes first.

## Gameplay
- UI and words in French.
- One new puzzle per day, at midnight America/Montreal.
- Archive to play missed days.
- 4 images, one word, a set of letter tiles.
- Letter tiles have no accents or ligatures (É -> E, Œ -> OE). Keep the accented word for display.
- Coins: earned by solving, spent on hints, never sold. Starting values (tunable): start 200, solve +10, reveal a letter 30, remove wrong letters 40.

## Accounts
- Google sign-in AND username + password.
- The admin can create a username/password user and reset the password.
- No self-registration.
- Google sign-in only works for emails the admin has allowed.
- Long-lived session, so the player rarely has to sign in.
- Roles: `player`, `admin`.

## Admin (remote access, `admin` role only)
- Create users and reset passwords.
- Create, edit and schedule puzzles.
- Search, approve and replace images.
- Warn when fewer than 14 days of puzzles are scheduled.

## Stack
- C#, Blazor Web App (interactive server).
- PostgreSQL, accessed through Data API Builder (DAB). No Entity Framework.
- DAB is reachable only inside the Docker network.
- Authentication in the Blazor app: cookies, Google provider, `PasswordHasher<T>` for passwords.
- Answers are checked on the server and never sent to the browser before the puzzle is solved.

## Images
- Stock photos (Pexels or Pixabay), reviewed by hand.
- Stored on a server volume, with source, author and license notes.
- Check each provider's terms before automating downloads.

## Words
- Common French nouns with several meanings, 3 to 8 letters.
- Lexique (lexique.org) as the word source; check its license.

## Hosting
- Docker Compose on my home server, exposed through existing Traefik + Cloudflare.
- Back up the database and image volume. This is the point of the project: no lost progress.

## First milestone
1. Compose file: app, DAB, PostgreSQL.
2. Login with username/password, admin seeded from environment variables.
3. Play today's puzzle, with saved progress and coins.
4. Admin: create a user and a puzzle (manual image upload).

Later: Google sign-in, image search, LLM-assisted puzzle generation, archive.
