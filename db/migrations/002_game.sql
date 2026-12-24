CREATE TABLE users (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    username            text NOT NULL CHECK (username <> ''),
    -- Upper-case copy, so that "Marie" and "marie" are the same account.
    normalized_username text NOT NULL UNIQUE,
    password_hash       text NOT NULL,
    role                text NOT NULL CHECK (role IN ('player', 'admin')),
    starting_coins      integer NOT NULL CHECK (starting_coins >= 0),
    created_at          timestamptz NOT NULL DEFAULT now()
);

-- The image file is stored on the images volume and named after the id.
CREATE TABLE images (
    id            uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    source        text NOT NULL DEFAULT '',
    author        text NOT NULL DEFAULT '',
    license_notes text NOT NULL DEFAULT '',
    created_at    timestamptz NOT NULL DEFAULT now()
);

-- Four required columns, rather than a child table, so that a puzzle
-- can never exist with fewer than four images.
CREATE TABLE puzzles (
    id         uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    play_date  date NOT NULL UNIQUE,
    -- Display word, with its accents and ligatures.
    word       text NOT NULL CHECK (char_length(word) BETWEEN 1 AND 8),
    -- Shuffled letter tiles, fixed at creation so that every device shows the same ones.
    tiles      text NOT NULL CHECK (tiles ~ '^[A-Z]+$'),
    image1_id  uuid NOT NULL REFERENCES images (id),
    image2_id  uuid NOT NULL REFERENCES images (id),
    image3_id  uuid NOT NULL REFERENCES images (id),
    image4_id  uuid NOT NULL REFERENCES images (id),
    created_at timestamptz NOT NULL DEFAULT now()
);

-- One row per solved puzzle. The primary key is what guarantees that
-- a puzzle pays its coins only once.
CREATE TABLE solved_puzzles (
    user_id      uuid NOT NULL REFERENCES users (id),
    puzzle_id    uuid NOT NULL REFERENCES puzzles (id),
    coins_earned integer NOT NULL CHECK (coins_earned >= 0),
    solved_at    timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (user_id, puzzle_id)
);

-- The balance is computed, never stored, so it cannot drift from the history.
CREATE VIEW coin_balances AS
SELECT u.id AS user_id,
       (u.starting_coins + coalesce(sum(s.coins_earned), 0))::integer AS coins
FROM users u
LEFT JOIN solved_puzzles s ON s.user_id = u.id
GROUP BY u.id;
