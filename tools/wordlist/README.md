# French Puzzle Word List (`tools/wordlist`)

Repeatable .NET 11 single-file C# tooling that extracts candidate French nouns for Pige-Mot puzzles from **Lexique 3.83**.

## Files

| File | Purpose |
| --- | --- |
| `ExtractWordlist.cs` | Single-file C# extractor (no NuGet packages) that downloads Lexique 3.83 into `.cache/`, records its SHA-256, and generates `candidates.csv`. |
| `VerifyWordlist.cs` | Single-file C# automated check runner covering ligatures, accents, cedillas, length bounds, review preservation, exclusions, and determinism. |
| `ligatures.csv` | Reviewed classification of all Lexique 3.83 candidate nouns containing `oe` or `ae`. |
| `exclusions.txt` | Optional list of words to exclude (one per line; `#` comments ignored). Empty by default so nothing is removed silently. |
| `candidates.csv` | Extracted candidate list at the default threshold (5 per million), licensed under CC BY-SA 4.0. |
| `source.sha256` | Recorded SHA-256 checksum of the downloaded `Lexique383.tsv`. |
| `LICENSE-DATA.md` | Attribution, CC BY-SA 4.0 license link, and summary of changes made to Lexique 3.83. |
| `.gitignore` | Ignores `.cache/` so the ~25 MB source TSV is never committed. |

## Prerequisites

- .NET 11 SDK (`dotnet --version` >= 11.0). No Docker or NuGet restore is required.

## Extract or Refresh `candidates.csv`

From the repository root:

```bash
dotnet run tools/wordlist/ExtractWordlist.cs
```

On the first run, the script downloads `https://www.lexique.org/databases/Lexique383/Lexique383.tsv` into `tools/wordlist/.cache/Lexique383.tsv` (git-ignored) and writes its SHA-256 to `tools/wordlist/source.sha256`. Subsequent runs reuse the cached file.

### Options

Pass options after `--`:

```bash
dotnet run tools/wordlist/ExtractWordlist.cs -- --threshold 10
```

| Option | Default | Description |
| --- | --- | --- |
| `--threshold <value>` | `5` | Minimum frequency per million (`max(freqlemfilms2, freqlemlivres)`). |
| `--source <path>` | `tools/wordlist/.cache/Lexique383.tsv` | Local path to `Lexique383.tsv`. |
| `--output <path>` | `tools/wordlist/candidates.csv` | Destination CSV file. Existing `multiple_meanings` and `notes` values are preserved. |
| `--ligatures <path>` | `tools/wordlist/ligatures.csv` | Reviewed `oe`/`ae` classification CSV. The script fails if any kept word with `oe` or `ae` is missing. |
| `--exclusions <path>` | `tools/wordlist/exclusions.txt` | Optional exclusion list (matches display word, raw word, or tile form, case-insensitively). |
| `--sha256-file <path>` | `tools/wordlist/source.sha256` | File where the source SHA-256 is written. |
| `--no-sha256-file` | off | Skip writing the SHA-256 file. |
| `--no-download` | off | Fail instead of downloading if `--source` does not exist. |

## Run Automated Checks

From the repository root:

```bash
dotnet run tools/wordlist/VerifyWordlist.cs
```

This runs end-to-end checks on synthetic fixtures covering:
- Ligature restoration and non-ligature preservation (`cœur` -> `COEUR` 5 letters, `œil` -> `OEIL` 4 letters, `moelle` -> `MOELLE` no ligature, `maestro` -> `MAESTRO`, `cæcum` -> `CAECUM`)
- Accents and cedillas (`été` -> `ETE`, `leçon` -> `LECON`)
- Tile length boundaries (2-letter and 9-letter words excluded, including 9-letter ligature expansions; 3-letter and 8-letter words kept)
- Merging duplicate rows, filtering non-`NOM`/non-lemma rows, and frequency threshold filtering
- Exclusions file support and hard failure on unclassified `oe`/`ae` words
- Preservation of `multiple_meanings` and `notes` across re-runs (including commas and quotes)
- Byte-for-byte identical output on a second run

## Output Format

`candidates.csv` is UTF-8 (no BOM, LF line endings) sorted by `frequency` descending, then `word` ascending (ordinal):

- `word`: French display spelling with accents and restored `œ`/`æ` ligatures.
- `tiles`: Uppercase ASCII `A`–`Z` tile form (`Œ` -> `OE`, `Æ` -> `AE`, accents/cedillas removed).
- `length`: Character count of `tiles` (3 to 8).
- `gender`: Grammatical gender from Lexique (`m`, `f`, `f/m`, or empty when invariant/unspecified).
- `frequency`: `max(freqlemfilms2, freqlemlivres)` per million, formatted to 2 decimal places.
- `homographs`: Value of `nbhomogr` from Lexique.
- `multiple_meanings`: Empty by default for human review; preserved on re-runs.
- `notes`: Empty by default for human review; preserved on re-runs.

## Data License

Lexique 3.83 is licensed under **CC BY-SA 4.0**. Because `candidates.csv` is adapted from Lexique 3.83, it is also distributed under **CC BY-SA 4.0**. See [`LICENSE-DATA.md`](LICENSE-DATA.md) for full attribution, license links, and the list of changes.

## Finding Nouns with Multiple Meanings (Polysemy)

Lexique 3.83 does not record how many distinct meanings a noun has (its `nbhomogr` column counts homographs across parts of speech, such as *porte* noun vs. verb, rather than distinct noun senses). Below is a comparison of three ways to identify good multi-meaning puzzle words for a simple-user:

| Approach | License | Pros | Cons |
| --- | --- | --- | --- |
| **1. French Wiktionary (Wiktionnaire / Kaikki.org JSONL extracts)** | CC BY-SA 4.0 / GFDL (compatible with Lexique's CC BY-SA 4.0) | Free, actively maintained, structured per-part-of-speech definitions; easy to count noun senses automatically and even inspect glosses. | Raw sense counts are noisy: archaic, technical, regional, and fine-grained sub-senses inflate the count even when only one meaning is visually depictable. |
| **2. WOLF (WordNet Libre du Français) / Open Multilingual WordNet** | CeCILL-C (permissive, compatible with CC BY-SA 4.0) | Groups lemmas into semantic synsets (distinct concepts), which avoids some dictionary sub-sense inflation. | Smaller coverage of everyday modern French, some noisy automatic translations from Princeton WordNet, and no longer actively maintained. |
| **3. Manual review in `candidates.csv`** | Original curation (no extra third-party license) | "4 Pics 1 Word" needs *visually distinct, everyday* meanings (e.g., *avocat*, *souris*, *glace*, *carte*) that work well as four photos for a simple-user—something no lexical database scores reliably. At 1 puzzle per day (365/year), reviewing candidates in small batches is fast. | Requires human time to scan the list; without a hint column, the reviewer must think of secondary meanings themselves. |

### Recommendation

Use **manual review** as the source of truth—recording decisions directly in the `multiple_meanings` and `notes` columns of `candidates.csv`, which `ExtractWordlist.cs` preserves on every run. If a faster triage pass is ever wanted later, add an optional offline helper that joins **French Wiktionary (Kaikki.org JSONL)** noun sense counts as a sorting hint only (its CC BY-SA 4.0 license matches Lexique), while keeping human judgment in charge of which words become puzzles.
