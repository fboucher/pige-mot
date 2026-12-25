-- What the background service did with each word it tried. A rejected word is not tried again.
CREATE TABLE generator_log (
    id            uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    word          text NOT NULL,
    outcome       text NOT NULL CHECK (outcome IN ('published', 'rejected', 'failed')),
    -- Why, in French, for the admin.
    detail        text NOT NULL DEFAULT '',
    -- Claude tokens used to check the pictures.
    input_tokens  integer NOT NULL DEFAULT 0,
    output_tokens integer NOT NULL DEFAULT 0,
    created_at    timestamptz NOT NULL DEFAULT now()
);

-- One row, so that the admin's pause survives a restart.
CREATE TABLE generator_settings (
    id     integer PRIMARY KEY CHECK (id = 1),
    paused boolean NOT NULL DEFAULT false
);
INSERT INTO generator_settings (id) VALUES (1);
