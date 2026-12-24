-- Google accounts that may sign in, and the user each one signs in as. An email always belongs to
-- an existing user, so signing in with Google or with a password gives the same progress.
CREATE TABLE allowed_emails (
    -- Lower case, as compared at sign-in.
    email      text PRIMARY KEY CHECK (email = lower(email) AND email LIKE '%_@_%'),
    user_id    uuid NOT NULL REFERENCES users (id),
    created_at timestamptz NOT NULL DEFAULT now()
);
