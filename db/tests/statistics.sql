-- Run by run.sh on an empty, migrated database.
BEGIN;

INSERT INTO users (id, username, normalized_username, password_hash, role, starting_coins, created_at)
SELECT ('00000000-0000-0000-0000-00000000000' || n)::uuid, name, upper(name), 'x', role, 100, now() - interval '20 days'
FROM (VALUES (1, 'alice', 'player'), (2, 'bruno', 'player'), (3, 'chef', 'admin')) u(n, name, role);

INSERT INTO images (id) VALUES ('10000000-0000-0000-0000-000000000001');
INSERT INTO puzzles (id, word, tiles, image1_id, image2_id, image3_id, image4_id)
SELECT ('20000000-0000-0000-0000-00000000000' || n)::uuid, 'chat', 'CHAT', i, i, i, i
FROM generate_series(1, 3) n, (SELECT '10000000-0000-0000-0000-000000000001'::uuid AS i) x;

CREATE FUNCTION pg_temp.u(n int) RETURNS uuid LANGUAGE sql AS $$ SELECT ('00000000-0000-0000-0000-00000000000' || n)::uuid $$;
CREATE FUNCTION pg_temp.p(n int) RETURNS uuid LANGUAGE sql AS $$ SELECT ('20000000-0000-0000-0000-00000000000' || n)::uuid $$;
CREATE FUNCTION pg_temp.act(u int, p int, kind text, ago interval) RETURNS void LANGUAGE sql AS $$
    INSERT INTO player_actions (user_id, puzzle_id, kind, created_at) VALUES (pg_temp.u(u), pg_temp.p(p), kind, now() - ago)
$$;

-- Alice: a first visit of 3 minutes, two days ago, with word 1 solved after a wrong answer.
-- A second visit of 1 minute, today, with word 2 solved at once with a hint.
INSERT INTO player_puzzles VALUES (pg_temp.u(1), 1, pg_temp.p(1)), (pg_temp.u(1), 2, pg_temp.p(2));
SELECT pg_temp.act(1, 1, 'opened', '2 days 10 minutes');
SELECT pg_temp.act(1, 1, 'wrong', '2 days 9 minutes');
SELECT pg_temp.act(1, 1, 'solved', '2 days 7 minutes');
SELECT pg_temp.act(1, 2, 'opened', '2 minutes');
SELECT pg_temp.act(1, 2, 'hint', '90 seconds');
SELECT pg_temp.act(1, 2, 'solved', '1 minute');
INSERT INTO solved_puzzles VALUES (pg_temp.u(1), pg_temp.p(1), 10, now() - interval '2 days 7 minutes'),
                                  (pg_temp.u(1), pg_temp.p(2), 10, now() - interval '1 minute');
INSERT INTO hints VALUES (pg_temp.u(1), pg_temp.p(2), 0, 30, now() - interval '90 seconds');

-- Bruno: stuck on word 1 for ten days.
INSERT INTO player_puzzles VALUES (pg_temp.u(2), 1, pg_temp.p(1));
SELECT pg_temp.act(2, 1, 'opened', '10 days');
SELECT pg_temp.act(2, 1, 'wrong', '10 days' - interval '1 minute');

-- The admin plays too, and must not count.
INSERT INTO player_puzzles VALUES (pg_temp.u(3), 1, pg_temp.p(1));
SELECT pg_temp.act(3, 1, 'opened', '1 hour');
SELECT pg_temp.act(3, 1, 'wrong', '59 minutes');
INSERT INTO solved_puzzles VALUES (pg_temp.u(3), pg_temp.p(1), 10, now());

DO $$
DECLARE a player_stats; b player_stats; w word_stats; g global_stats;
BEGIN
    ASSERT (SELECT count(*) FROM player_stats) = 2, 'admins are not players';

    SELECT * INTO a FROM player_stats WHERE username = 'alice';
    ASSERT a.last_visit_seconds = 60 AND a.last_visit_solved = 1, format('last visit: %s', a);
    ASSERT a.visit_seconds = 120 AND a.solved_per_visit = 1, format('visits: %s', a);
    ASSERT a.coins = 90 AND a.solved = 2 AND a.hints = 1 AND a.wrong = 1, format('totals: %s', a);
    ASSERT a.days7 = 2 AND a.days30 = 2 AND a.words_left = 1 AND a.hints_per_solved = 0.5, format('days: %s', a);

    SELECT * INTO b FROM player_stats WHERE username = 'bruno';
    ASSERT b.days7 = 0 AND b.days30 = 1 AND b.solved = 0 AND b.wrong = 1 AND b.hints_per_solved IS NULL, format('bruno: %s', b);

    SELECT * INTO w FROM word_stats WHERE puzzle_id = pg_temp.p(1);
    ASSERT w.received = 2 AND w.solved = 1 AND w.solved_without_hint = 1 AND w.stopped = 1, format('word 1: %s', w);
    ASSERT w.first_try = 0 AND w.tracked_solves = 1 AND w.wrong_per_player = 1 AND w.typical_seconds = 180, format('word 1: %s', w);

    SELECT * INTO w FROM word_stats WHERE puzzle_id = pg_temp.p(2);
    ASSERT w.first_try = 1 AND w.hints = 1 AND w.solved_without_hint = 0 AND w.typical_seconds = 60, format('word 2: %s', w);

    SELECT * INTO w FROM word_stats WHERE puzzle_id = pg_temp.p(3);
    ASSERT w.received = 0 AND w.solved = 0 AND w.wrong_per_player IS NULL, format('word 3: %s', w);

    SELECT * INTO g FROM global_stats;
    ASSERT g.coins = 190 AND g.solved = 2 AND g.hints = 1 AND g.wrong = 2, format('global: %s', g);
    ASSERT g.active7 = 1 AND g.active30 = 2 AND g.visit_seconds = 60, format('global: %s', g);

    ASSERT (SELECT count(*) = 30 AND sum(solved) = 2 FROM daily_solved), 'solved per day';
    ASSERT (SELECT count(*) = 8 AND sum(players) = 2 FROM weekly_new_players), 'new players per week';
END $$;

ROLLBACK;
