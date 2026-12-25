-- Anyone can now register with Google, so the admin needs a way to shut an account out.
ALTER TABLE users ADD COLUMN blocked boolean NOT NULL DEFAULT false;
