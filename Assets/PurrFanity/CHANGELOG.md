# Changelog

## [0.3.0] - 2026-12-09

### Added
- German (`de`) word lists. Feminine and plural forms are listed on their own (`Idiotin`, `Idiotinnen`), adjective endings are caught with prefixes (`beschissen*`), compounds by their roots (`*fick*`, `arsch*`, `*arsch`), and `ß` reads as `ss`. Replace Similar words keep the original's gender (`das Arschloch` becomes `das Ekel`).
- Look-alikes between German and the other languages (`dick`, `hell`, `Ass`, `Kuss`, `Fagott`) are decided by the words around them.
- Evasion: a symbol or digit can stretch a letter (`fa4g`, `f@@g`).
- Evasion: symbols stuck in between letters are skipped (`fu|ck`, `sh$it`).
- Evasion: symbols drawn as one letter are read as that letter (`|_|`, `|\|`, `|<`, `()`, `/\`, `|3`).
- Evasion: more look-alike characters: `¡ § © ® ¥ ( < [ {`, `ƒ`, `µ`, small caps (`ꜰᴜᴄᴋ`), circled letters (`ⓕⓤⓒⓚ`) and more Cyrillic and Greek letters.
- Evasion: a lone symbol counts when a word is spelled out (`f u | c k`).
- `ProfanityDictionary.Reserve`, to size the tables once before loading.
- `en`: `phag`, `phags`, `phagg*`.

### Changed
- New profiles load `en`, `hu` and `de`.
- Word lists are kept in a few flat arrays instead of an object per letter, and are read in place without cutting the text into strings. Loading all three languages leaves about 20 KB of garbage instead of about 230 KB, and the lists take about 260 KB of memory instead of about 820 KB.
- Built-in list files are unloaded once read (in play mode).
- Matching is about 20% faster.
- `hu`: insults built from ordinary words are only listed as `te X` (`te gyökér`, `te kutya`, `te patkány`). Animal names mostly used for teasing (`te ló`, `te majom`, `te szamár`, `te birka`) and most `X vagy` forms were removed. Compounds are still caught by their roots (`te lóbaszó`).
- `hu`: `fogyi` is only filtered as `te fogyi`, it's also diet slang.

### Fixed
- `hu`: ordinary words no longer filtered: `mészáros` and `mészárlás` typed without accents, `cigánykerék`, `cigánypecsenye`, `cigányútra`, `Szarajevó`, `Balatonszárszó`, and German `Faszination`, `faszinierend` and `Faszie`.

## [0.2.1] - 2026-11-28

### Fixed
- A crash on messages with a word made only of symbols (`hey !!!`, or text already masked with the Symbols style).

## [0.2.0] - 2026-11-28

### Added
- Hungarian (`hu`) word lists, including compound swearing (`lószar`, `seggarc`) and insults built from ordinary words.
- Several languages at once: mixed messages work, and words that are fine in one language but filtered in another (`asz` / `ass`) are decided by their letters, the words around them, the sender's language and the profile's Fallback Language (English by default).
- `Filter`, `TryFilter`, `Contains` and `Check` take an optional sender language.
- Languages, Fallback Language and a Word List's language are picked from a dropdown, and Try it has a Sender Language dropdown.
- `allow.txt` takes pieces for roots that hide inside ordinary words (`*szarv*`), and a word typed with other accents is a different word (`szár` isn't `szar`).

### Changed
- New profiles load all built-in languages.
- Less garbage on matches: one swap is 72 bytes, down from about 240. `Filter`, `TryFilter` and `[PurrFiltered]` skip the list of matches, allowed and common words are looked up without building a string, and uppercase replacements no longer allocate.
- Breaking: public properties renamed to PascalCase (`Filter`, `Enabled`, `Action`, `MaskStyle`, ...).

## [0.1.0] - 2026-11-21

### Added
- First release: English (`en`) word lists in categories, profiles, custom word lists, allowed words and the `[PurrFiltered]` attribute.
- Mask styles: All (`****`), Vowels (`f*ck`), KeepFirst (`f***`), KeepEnds (`f**k`) and Symbols (`@#$%`).
- Words split up by spaces are caught (`fu ck`, `f u ck`), with `common.txt` keeping `pen is` clean.
- Doubled letters count as stretched (`shiit`), with real words like `Shiite` and `assess` allowed.
- Profiles can be turned off with Enabled, letting text through unchanged.

### Changed
- Namespaces changed from `PurrNet.PurrFanity` to `PurrFanity`.
