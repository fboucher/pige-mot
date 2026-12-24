-- Images are kept once saved, and can be used by several puzzles. These words, from the photo's
-- own tags and the search that found it, help to find it again.
ALTER TABLE images ADD COLUMN tags text NOT NULL DEFAULT '';
