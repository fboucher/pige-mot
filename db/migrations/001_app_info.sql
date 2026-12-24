-- Minimal table that proves the app -> DAB -> PostgreSQL path works.
-- Written to be safe on databases created before migrations were tracked.
CREATE TABLE IF NOT EXISTS app_info (
    key   text PRIMARY KEY,
    value text NOT NULL
);

INSERT INTO app_info (key, value)
VALUES ('welcome', 'Bienvenue dans Pige-Mot !')
ON CONFLICT (key) DO NOTHING;
