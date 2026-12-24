# Photo search

With a Pixabay API key, each picture of the puzzle form has **Chercher une photo**. The admin searches in French or English, clicks a photo, and saves. A word chosen in **Idées** already has a search for each picture. Without a key, pictures are uploaded by hand as before.

1. Read Pixabay's [terms](https://pixabay.com/service/terms/) and [license summary](https://pixabay.com/service/license-summary/). Our [review](image-providers.md) could not open these two pages.
2. Create a Pixabay account. The [API documentation](https://pixabay.com/api/docs/) then shows its key, in the list of parameters.
3. Put it in `.env`, then run `docker compose up -d`:

   ```dotenv
   PIXABAY_API_KEY=
   ```

How the app follows Pixabay's rules:

- It searches only when the admin asks, and remembers each answer for 24 hours, until it restarts.
- The search results come from Pixabay's servers. A chosen photo is copied to the `images` volume, and players only ever load that copy.
- The source page, author and license are saved with the picture. Players never receive them, because the address of the page describes the photo and could give away the answer.
- The key stays on the server.
