# Sign in with Google

Google sign-in is off until it has a client id. The sign-in page then shows **Continuer avec Google**, and **Utilisateurs** lists the allowed addresses.

1. In the [Google Cloud console](https://console.cloud.google.com/auth/clients), create an OAuth client of type **Web application**.
2. Add the authorized redirect URI, with your own host name. For a test on your machine, use `http://localhost:8080/connexion/google/retour`.

   ```
   https://pige-mot.example.com/connexion/google/retour
   ```

3. Put the client id and secret in `.env`, then run `docker compose up -d`:

   ```dotenv
   GOOGLE_CLIENT_ID=
   GOOGLE_CLIENT_SECRET=
   ```

4. In the console, **publish the app** (Audience, then **Publish app**). While it is in testing mode, only the test users listed there can sign in, so nobody else can register.

## Who can sign in

Anyone with a verified Google address can register by signing in: they get a player account, with their own order of words and their own coins. Accounts with a username and password are still created by the admin only.

To let a Google address use an account that already exists, add it in **Utilisateurs** before its first sign-in. If it is already registered, remove it there first.

**Bloquer** shuts an account out of the game and signs it out on all its devices. Removing an address only unlinks it: its next sign-in finds or creates an account again.

The page `/confidentialite` tells players what is stored. Google may ask for its address when you publish the app.
