-- What players did and when, for the admin's statistics. A wrong answer is only recorded as such:
-- what was typed is never kept.
CREATE TABLE player_actions (
    id         uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id    uuid NOT NULL REFERENCES users (id) ON DELETE CASCADE,
    puzzle_id  uuid NOT NULL REFERENCES puzzles (id) ON DELETE CASCADE,
    kind       text NOT NULL CHECK (kind IN ('opened', 'wrong', 'hint', 'solved')),
    created_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX player_actions_by_user ON player_actions (user_id, created_at);
