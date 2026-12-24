-- Words the admin has looked at while preparing puzzles: suggestions waiting for a decision, and
-- words that were rejected, so that they are not offered again. A word that becomes a puzzle keeps
-- its row, which holds the search terms for its pictures.
CREATE TABLE word_ideas (
    -- The word is not the key: Data API Builder fails to create a row whose key has accents.
    id         uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    -- Lower case, with its accents.
    word       text NOT NULL UNIQUE CHECK (char_length(word) BETWEEN 1 AND 8),
    rejected   boolean NOT NULL DEFAULT false,
    -- What the word can mean, in French. Empty when the word was rejected from the word list.
    meanings   text NOT NULL DEFAULT '',
    -- One search term per picture.
    term1      text NOT NULL DEFAULT '',
    term2      text NOT NULL DEFAULT '',
    term3      text NOT NULL DEFAULT '',
    term4      text NOT NULL DEFAULT '',
    created_at timestamptz NOT NULL DEFAULT now()
);
