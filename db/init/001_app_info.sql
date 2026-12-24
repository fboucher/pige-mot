-- Runs once, when the database volume is empty.
-- Minimal table that proves the app -> DAB -> PostgreSQL path works.
CREATE TABLE app_info (
    key   text PRIMARY KEY,
    value text NOT NULL
);

INSERT INTO app_info (key, value)
VALUES ('welcome', 'Bienvenue dans Pige-Mot !');
