# Photo search

With a Pixabay API key, the puzzle form shows photos for each picture by itself, as soon as the word is known. A word chosen in **Idées** has its own search for each picture. Any other word is searched as it is written, and the admin can change the search.

Clicking a photo copies it to the **Banque d'images** at once. An image stays there when a word no longer uses it, and can be used again for other words. Open the bank from **Mots** to see all images or delete unused ones. The bank also works without a key, with pictures uploaded by hand.

1. Read Pixabay's [terms](https://pixabay.com/service/terms/) and [license summary](https://pixabay.com/service/license-summary/). Our [review](image-providers.md) could not open these two pages.
2. Create a Pixabay account. The [API documentation](https://pixabay.com/api/docs/) then shows its key, in the list of parameters.
3. Put it in `.env`, then run `docker compose up -d`:

   ```dotenv
   PIXABAY_API_KEY=
   ```

How the app follows Pixabay's rules:

- It searches for the word the admin or the [robot](generator.md) is working on, and remembers each answer for 24 hours, until it restarts.
- The search results come from Pixabay's servers. A chosen photo is copied to the `images` volume, and players only ever load that copy.
- The source page, author and license are saved with the picture. Players never receive them, because the address of the page describes the photo and could give away the answer.
- The key stays on the server.
