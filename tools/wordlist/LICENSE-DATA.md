# Data License Notice

`candidates.csv` is an adapted word list derived from **Lexique 3.83**, a French lexical database created by **Boris New, Christophe Pallier, and contributors** (available at <https://www.lexique.org/>).

## License

As stated on <https://www.lexique.org/> and in `README-Lexique.md` (`https://www.lexique.org/databases/Lexique383/README-Lexique.md`), Lexique 3.83 is distributed under the **Creative Commons Attribution-ShareAlike 4.0 International (CC BY-SA 4.0)** license:

- License summary and legal code (English): <https://creativecommons.org/licenses/by-sa/4.0/>
- Legal code (French, as linked from lexique.org): <https://creativecommons.org/licenses/by-sa/4.0/legalcode.fr>

Because `candidates.csv` is an adaptation of Lexique 3.83, it is distributed under the same **CC BY-SA 4.0** license.

## Source

- Dataset: Lexique 3.83 (`https://www.lexique.org/databases/Lexique383/Lexique383.tsv`)
- Recorded SHA-256: see [`source.sha256`](source.sha256)
- Primary citation:
  - New, B., Pallier, C., Brysbaert, M., & Ferrand, L. (2004). *Lexique 2: A New French Lexical Database.* Behavior Research Methods, Instruments, & Computers, 36(3), 516–524.
  - New, B., Brysbaert, M., Veronis, J., & Pallier, C. (2007). *The Use of Film Subtitles to Estimate Word Frequencies.* Applied Psycholinguistics, 28(4), 661–677.

## Changes Made

`candidates.csv` was produced from `Lexique383.tsv` by `ExtractWordlist.cs` with the following modifications:

1. Filtered rows to French noun lemmas (`cgram == "NOM"` and `islem == 1`), merging any rows sharing the same orthographic form.
2. Restored standard French `œ` and `æ` ligatures in the display spelling using the reviewed classification list in [`ligatures.csv`](ligatures.csv).
3. Computed an uppercase ASCII tile form (`tiles`: ligatures expanded to `OE`/`AE`, accents and cedillas stripped) and kept only words whose tile form is 3 to 8 letters (`A`–`Z`).
4. Computed `frequency` as `max(freqlemfilms2, freqlemlivres)` and kept words meeting the configured threshold (default: 5 per million).
5. Selected and renamed a subset of columns (`word, tiles, length, gender, frequency, homographs`), added empty review columns (`multiple_meanings, notes`), and sorted by `frequency` descending, then `word` ascending.
6. Supported optional exclusions via [`exclusions.txt`](exclusions.txt).
