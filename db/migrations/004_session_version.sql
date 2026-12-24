-- Raised to sign a user out everywhere, for example when the password is reset.
ALTER TABLE users ADD COLUMN session_version integer NOT NULL DEFAULT 0;
