# Changelog

## [0.5.0] - 2026-12-30

### Changed
- The README links the new Unreal version, [PurrFanity-Unreal](https://github.com/s1ckboii/PurrFanity-Unreal). Nothing else changed.

## [0.4.0] - 2026-12-28

### Changed
- The filter and the word lists moved to the new [PurrFanity Core](https://github.com/s1ckboii/PurrFanity-Core) package (`dev.purrnet.purrfanity.core`). PurrFanity adds it to your project by itself, and swaps it for a newer one when an update needs it.
- Breaking when updating from 0.3.x with scripts that use PurrFanity: they show errors until Core is there, and Unity can't add it while there are errors. Add Core's git URL once, see [Installation](https://github.com/s1ckboii/PurrFanity-Unity#installation).
- The repository is now PurrFanity-Unity, old URLs redirect to it.
- `PurrFanity` is now `Profanity`, so `Profanity.Filter(...)` instead of `PurrFanity.Filter(...)`. The old name clashed with the `PurrFanity` namespace and didn't compile with `using PurrFanity;` at the top of a file. `PurrFanity` still works for now with an obsolete warning, and will be removed in a later version.
- Profiles load their word lists through Core's `WordListLoader`, with the same languages and words as before.

## [0.3.6] - 2026-12-22

### Added
- `TryFilterNonAlloc`: filters into a `StringBuilder` you keep, allocating nothing (TextMeshPro's `SetText` takes it as is).
- `TryCheckNonAlloc`: filters into a `StringBuilder` and puts the matches in a list you keep, allocating nothing.
- `ProfanityFilter.Contains(text, out categories)`.
- **Add all** next to a profile's Languages list, for every language and region in the project.

### Changed
- `PurrFanity.Contains(text, out categories)` allocates nothing (it built a whole `Check` result before).
- `ProfanityMatch` is 24 bytes instead of 56: `word`, `category` and `language` are read from the list entry instead of copied, so `Check` allocates 32 B less per match.
- A blocked `[PurrFiltered]` call allocates nothing and reads the text once instead of twice. `onCallBlocked`'s `call.result.matches` is a reused list now.
- Shorter summaries on the filter methods, the tooltips your IDE shows for `Filter`, `TryFilter`, `TryFilterNonAlloc`, `TryCheckNonAlloc` and `Contains`.
- Try it's Sender Language lists each language once instead of every region, a region is read as its language there.
- README performance numbers are measured in a Unity release build now.

### Fixed
- Named profiles (`[PurrFiltered(profile: "Strict")]`, `GetProfile`, `RegisterProfile`) could corrupt their cache when used from several threads at once.

## [0.3.5] - 2026-12-21

### Added
- Regions: a language can have region folders next to its shared one (`en-US`, `en-GB`, `en-AU`, `es-ES`), for words that are fine in one region and filtered in another. `en-GB` loads `en` and `en-GB`, plain `en` loads every region. See [Regions](https://github.com/s1ckboii/PurrFanity-Core/blob/release/Documentation~/WordLists.md#regions).
- `en-GB`, `en-AU`: `bloody` and `bugger` (now only filtered there), `fanny`, `shag` and `slag`. `pissed` becomes `sloshed` there. `fag break` and `fag end` are allowed in `en-GB`.
- `en-US`: `tramp` (now only filtered there). `pissed` still becomes `ticked` there.
- `en`: `pissed off` becomes `ticked off`. `fanny pack` and `shag carpet` are allowed.
- Spanish (`es`) word lists, with Spain (`es-ES`) as its first region. Replace Similar words keep the gender and number of the original (`estúpida` becomes `boba`, `malditas` becomes `condenadas`).
- Finnish (`fi`) word lists by [Hamunii](https://github.com/hamunii), still in progress: swearing, sexual terms and insults so far. New profiles don't load it yet, add `fi` to Languages to try it.
- `silly.txt` for each language: Replace Silly picks words in the filtered word's language (`qué minino`, `ezt a cica`).
- CREDITS.md, for the people who helped.
- Custom Silly Words on profiles, for every language or for one. `ProfanityProfile.SetSillyWords`, `GetSillyWords`, `ProfanityFilterSettings.SetSillyWords`, `GetSillyWords`, `ClearSillyWords`, `ProfanityDictionary.AddSilly`, `GetSillyWords` and `WordListParser.ParseSilly`.

### Changed
- New profiles load `en-US`, `en-GB`, `en-AU`, `hu`, `de` and `es-ES`. Existing profiles get `en` swapped for `en-US`, `en-GB` and `en-AU` when loaded, and need `es-ES` added.
- The Languages list shows regions in place of a language that has them. Fallback Language, Custom Silly Words and Word Lists show only languages, a region counts as its language there.
- A word listed in more than one language takes its replacement from the language it's used in, then the sender's language, then English, then the first language loaded (`eres una idiota` becomes `eres una papanatas`, `idióta vagy` stays `buta vagy`).
- `ProfanityFilterSettings.SillyWords` is empty by default and, when set, is used for every language over the built-in `silly.txt` files.
- The profile's Silly Words list is now Custom Silly Words. A list that was changed from the old default is kept as the words for every language, the untouched default is dropped so the built-in `silly.txt` files are used.
- Look-alikes: `vergaß` in `de`, `külön`, `Marika`, `kono` and `KTM` in `es` are decided by the words around them or allowed.

### Fixed
- A longer entry is used over a shorter wildcard, so `das Arschloch` becomes `das Ekel` (it got a silly word because `arsch*` matched first).
- `de`: `Ärsche` wasn't filtered.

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