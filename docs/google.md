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

4. In **Utilisateurs**, allow a Google address and choose the account it signs in as.

An address always belongs to an existing account, so the player has the same words and coins with Google as with a password. No account is ever created by signing in. Removing an address also signs that account out on all its devices.

While the Google app is in testing mode, add each address as a test user in the console too.
