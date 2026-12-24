-- One row per hint a player bought. The primary key is what guarantees that
-- the same hint is never paid twice.
CREATE TABLE hints (
    user_id      uuid NOT NULL REFERENCES users (id),
    puzzle_id    uuid NOT NULL REFERENCES puzzles (id),
    -- Position of the revealed letter, starting at 0, or -1 when the hint removed the wrong letters.
    letter_index integer NOT NULL CHECK (letter_index BETWEEN -1 AND 7),
    cost         integer NOT NULL CHECK (cost >= 0),
    bought_at    timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (user_id, puzzle_id, letter_index)
);

CREATE OR REPLACE VIEW coin_balances AS
SELECT u.id AS user_id,
       (u.starting_coins
        + coalesce((SELECT sum(s.coins_earned) FROM solved_puzzles s WHERE s.user_id = u.id), 0)
        - coalesce((SELECT sum(h.cost) FROM hints h WHERE h.user_id = u.id), 0))::integer AS coins
FROM users u;

-- The balance is checked here, and not only in the app, because two devices can buy at the same
-- time. Locking the user's row makes the second purchase wait and see what the first one spent.
CREATE FUNCTION refuse_unaffordable_hint() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    PERFORM 1 FROM users WHERE id = NEW.user_id FOR NO KEY UPDATE;
    IF (SELECT coins FROM coin_balances WHERE user_id = NEW.user_id) < NEW.cost THEN
        RAISE EXCEPTION 'Not enough coins' USING ERRCODE = 'check_violation';
    END IF;
    RETURN NEW;
END;
$$;

CREATE TRIGGER hints_affordable BEFORE INSERT ON hints
    FOR EACH ROW EXECUTE FUNCTION refuse_unaffordable_hint();
