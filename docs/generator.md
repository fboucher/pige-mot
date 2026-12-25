# The puzzle robot

With both API keys (see [suggestions](suggestions.md) and [photos](photos.md)), the app adds puzzles by itself:

1. It takes a suggested word, or asks Claude for new ones.
2. It searches Pixabay for each of the four pictures and keeps three candidates each.
3. Claude looks at the twelve pictures, chooses four, and approves the puzzle or not.
4. An approved puzzle is in the game at once. A refused word is not tried again, nor one that failed three times.

The **Robot** page shows what it did and why, pauses it, and tries a word on request.

## Settings

| `.env` setting | Default | Meaning |
| --- | --- | --- |
| `GENERATOR_DAILY_LIMIT` | 10 | Most words tried in a day. `0` turns the robot off. |
| `GENERATOR_TARGET` | 100 | It stops adding while the furthest player has this many puzzles left. |

It tries one word every 15 minutes, and pauses between requests to Pixabay.

## Cost

Claude is billed to your API account. In a test with `claude-sonnet-5-6` in December 2026, checking one word took about 5,200 input and 400 to 900 output tokens, which is under 2 US cents. Asking for new words costs about as much again for every eight words. Set a [spend limit](https://platform.claude.com/settings/limits).

## Pixabay

Pixabay asks that its API not be used for automated queries. The robot is slow on purpose, but Pixabay could still block the key. The game and the admin pages keep working if it does.
