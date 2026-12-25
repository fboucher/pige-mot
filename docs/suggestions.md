# Puzzle suggestions

**Idées** always offers common words from the word list. With a Claude API key, it also has a **Proposer des mots** button: Claude picks words with several meanings and gives a photo search for each of the four pictures. The admin then chooses the pictures. The [robot](generator.md) can also do all of this by itself.

1. Create an API key in the [Claude Console](https://platform.claude.com/settings/keys). Usage is billed to that account, so set a [spend limit](https://platform.claude.com/settings/limits) there.
2. Choose a [model](https://platform.claude.com/docs/en/about-claude/models/overview). Any current model works.
3. Put both in `.env`, then run `docker compose up -d`:

   ```dotenv
   ANTHROPIC_API_KEY=
   ANTHROPIC_MODEL=
   ```

The app calls Claude when the admin presses the button, and when the [robot](generator.md) works. Each request sends 300 random words from the list that are not used, suggested or rejected yet, and nothing about the players.
