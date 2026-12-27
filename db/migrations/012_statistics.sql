-- The admin's statistics. Admin accounts are left out of every number: their tests would skew them.
-- A visit is a run of actions less than 30 minutes apart. Days change at midnight in Montréal, as
-- in the game. "Typical" values are medians, so that one phone left open does not distort them.

CREATE VIEW stat_players AS
SELECT id, username, created_at, blocked FROM users WHERE role = 'player';

-- Every sign of life. Solved puzzles and hints also give the days played before actions were recorded.
CREATE VIEW stat_activity AS
SELECT t.user_id, t.at
FROM (SELECT user_id, created_at AS at FROM player_actions
      UNION ALL SELECT user_id, solved_at FROM solved_puzzles
      UNION ALL SELECT user_id, bought_at FROM hints) t
JOIN stat_players p ON p.id = t.user_id;

CREATE VIEW stat_visits AS
SELECT user_id, visit, min(created_at) AS started_at,
       extract(epoch FROM max(created_at) - min(created_at))::float8 AS seconds,
       count(DISTINCT puzzle_id) FILTER (WHERE kind = 'solved')::integer AS solved
FROM (SELECT g.*, count(*) FILTER (WHERE starts) OVER (PARTITION BY user_id ORDER BY created_at, id) AS visit
      FROM (SELECT a.*, coalesce(a.created_at - lag(a.created_at) OVER (PARTITION BY a.user_id ORDER BY a.created_at, a.id)
                                 >= interval '30 minutes', true) AS starts
            FROM player_actions a
            JOIN stat_players p ON p.id = a.user_id) g) v
GROUP BY user_id, visit;

-- One row per puzzle given to a player.
CREATE VIEW stat_plays AS
WITH actions AS (
    SELECT user_id, puzzle_id,
           bool_or(kind = 'opened') AS opened,
           count(*) FILTER (WHERE kind = 'wrong') AS wrong,
           min(created_at) FILTER (WHERE kind = 'solved') AS solved_at
    FROM player_actions
    GROUP BY user_id, puzzle_id),
-- The time since the previous action counts when that one was on the same puzzle, in the same visit.
steps AS (
    SELECT user_id, puzzle_id, created_at,
           created_at - lag(created_at) OVER w AS gap,
           lag(puzzle_id) OVER w AS previous_puzzle
    FROM player_actions
    WINDOW w AS (PARTITION BY user_id ORDER BY created_at, id)),
times AS (
    SELECT s.user_id, s.puzzle_id, sum(extract(epoch FROM s.gap))::float8 AS seconds
    FROM steps s
    JOIN actions a ON a.user_id = s.user_id AND a.puzzle_id = s.puzzle_id AND s.created_at <= a.solved_at
    WHERE s.previous_puzzle = s.puzzle_id AND s.gap < interval '30 minutes'
    GROUP BY s.user_id, s.puzzle_id),
current AS (
    SELECT user_id, max(position) AS position FROM player_puzzles GROUP BY user_id),
last_seen AS (
    SELECT user_id, max(at) AS at FROM stat_activity GROUP BY user_id)
SELECT g.user_id, g.puzzle_id,
       s.user_id IS NOT NULL AS solved,
       (SELECT count(*) FROM hints h WHERE h.user_id = g.user_id AND h.puzzle_id = g.puzzle_id) AS hints,
       coalesce(a.opened, false) AS tracked,
       coalesce(a.wrong, 0) AS wrong,
       -- Known from start to end: given and solved while actions were recorded.
       coalesce(a.opened AND a.solved_at IS NOT NULL, false) AS tracked_solve,
       CASE WHEN a.opened THEN t.seconds END AS seconds,
       s.user_id IS NULL AND g.position = c.position AND NOT p.blocked
           AND coalesce(l.at, p.created_at) < now() - interval '7 days' AS stopped
FROM player_puzzles g
JOIN stat_players p ON p.id = g.user_id
JOIN current c ON c.user_id = g.user_id
LEFT JOIN solved_puzzles s ON s.user_id = g.user_id AND s.puzzle_id = g.puzzle_id
LEFT JOIN actions a ON a.user_id = g.user_id AND a.puzzle_id = g.puzzle_id
LEFT JOIN times t ON t.user_id = g.user_id AND t.puzzle_id = g.puzzle_id
LEFT JOIN last_seen l ON l.user_id = g.user_id;

CREATE VIEW player_stats AS
SELECT p.id AS user_id, p.username,
       last.started_at AS last_visit_at,
       last.seconds AS last_visit_seconds,
       last.solved AS last_visit_solved,
       v.solved_per_visit,
       v.visit_seconds,
       b.coins,
       s.solved,
       h.hints,
       (SELECT count(*) FROM player_actions a WHERE a.user_id = p.id AND a.kind = 'wrong')::integer AS wrong,
       d.days7,
       d.days30,
       ((SELECT count(*) FROM puzzles WHERE NOT retired)
        - (SELECT count(*) FROM solved_puzzles x JOIN puzzles z ON z.id = x.puzzle_id AND NOT z.retired
           WHERE x.user_id = p.id))::integer AS words_left,
       h.hints::float8 / nullif(s.solved, 0) AS hints_per_solved
FROM stat_players p
JOIN coin_balances b ON b.user_id = p.id
LEFT JOIN LATERAL (SELECT * FROM stat_visits x WHERE x.user_id = p.id ORDER BY x.visit DESC LIMIT 1) last ON true
CROSS JOIN LATERAL (
    SELECT avg(solved)::float8 AS solved_per_visit,
           percentile_cont(0.5) WITHIN GROUP (ORDER BY seconds) AS visit_seconds
    FROM stat_visits x WHERE x.user_id = p.id) v
CROSS JOIN LATERAL (SELECT count(*)::integer AS solved FROM solved_puzzles x WHERE x.user_id = p.id) s
CROSS JOIN LATERAL (SELECT count(*)::integer AS hints FROM hints x WHERE x.user_id = p.id) h
CROSS JOIN LATERAL (
    SELECT count(DISTINCT day) FILTER (WHERE day > today - 7)::integer AS days7,
           count(DISTINCT day) FILTER (WHERE day > today - 30)::integer AS days30
    FROM (SELECT (x.at AT TIME ZONE 'America/Montreal')::date AS day,
                 (now() AT TIME ZONE 'America/Montreal')::date AS today
          FROM stat_activity x WHERE x.user_id = p.id) days) d;

CREATE VIEW word_stats AS
SELECT z.id AS puzzle_id, z.number, z.word, z.retired,
       count(y.user_id)::integer AS received,
       count(*) FILTER (WHERE y.solved)::integer AS solved,
       count(*) FILTER (WHERE y.solved AND y.hints = 0)::integer AS solved_without_hint,
       count(*) FILTER (WHERE y.tracked_solve AND y.wrong = 0)::integer AS first_try,
       count(*) FILTER (WHERE y.tracked_solve)::integer AS tracked_solves,
       coalesce(sum(y.hints), 0)::integer AS hints,
       (avg(y.wrong) FILTER (WHERE y.tracked))::float8 AS wrong_per_player,
       percentile_cont(0.5) WITHIN GROUP (ORDER BY y.seconds) AS typical_seconds,
       count(*) FILTER (WHERE y.stopped)::integer AS stopped
FROM puzzles z
LEFT JOIN stat_plays y ON y.puzzle_id = z.id
GROUP BY z.id;

CREATE VIEW global_stats AS
SELECT 1 AS id,
       (SELECT coalesce(sum(coins), 0) FROM player_stats)::integer AS coins,
       (SELECT coalesce(sum(solved), 0) FROM player_stats)::integer AS solved,
       (SELECT coalesce(sum(hints), 0) FROM player_stats)::integer AS hints,
       (SELECT coalesce(sum(wrong), 0) FROM player_stats)::integer AS wrong,
       (SELECT avg(solved)::float8 FROM stat_visits) AS solved_per_visit,
       (SELECT percentile_cont(0.5) WITHIN GROUP (ORDER BY seconds) FROM stat_visits) AS visit_seconds,
       (SELECT count(*) FROM player_stats WHERE days7 > 0)::integer AS active7,
       (SELECT count(*) FROM player_stats WHERE days30 > 0)::integer AS active30;

-- The last 30 days, including those without any solved word.
CREATE VIEW daily_solved AS
SELECT to_char(d.day, 'YYYY-MM-DD') AS day, count(s.user_id)::integer AS solved
FROM (SELECT (now() AT TIME ZONE 'America/Montreal')::date - n AS day FROM generate_series(0, 29) n) d
LEFT JOIN (SELECT x.user_id, (x.solved_at AT TIME ZONE 'America/Montreal')::date AS day
           FROM solved_puzzles x JOIN stat_players p ON p.id = x.user_id) s ON s.day = d.day
GROUP BY d.day;

-- The last 8 weeks, each named after its Monday.
CREATE VIEW weekly_new_players AS
SELECT to_char(w.week, 'YYYY-MM-DD') AS week, count(p.id)::integer AS players
FROM (SELECT date_trunc('week', now() AT TIME ZONE 'America/Montreal')::date - 7 * n AS week
      FROM generate_series(0, 7) n) w
LEFT JOIN stat_players p
    ON date_trunc('week', p.created_at AT TIME ZONE 'America/Montreal')::date = w.week
GROUP BY w.week;
