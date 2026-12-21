# Word lists

The built-in lists live in `Runtime/Resources/PurrFanity/WordLists/<language>/`, one text file per category. Your own Custom Words lists use the same format.

## Format

One entry per line, in plain lowercase. Case, accents, `sh1t`, `shiiit` and `s h i t` are handled by the filter, so each word only needs listing once.

| Entry | Matches |
|---|---|
| `word` | that whole word only |
| `word => clean, cleaner` | same, with replacements for Replace Similar |
| `word*` | words starting with it |
| `*word` | words ending with it |
| `*word*` | words containing it |
| `two words` | the words in that order |
| `# text` | a comment, ignored |

Different spellings still need their own line, the filter can't work out `fuking` from `fucking`.

Keep wildcards to stems that don't show up inside ordinary words. `*ass*` would catch `class`. If a wildcard catches a real word anyway, add that word to `allow.txt`.

## Files

| File | Category |
|---|---|
| `mild.txt` | light swearing, like damn and hell |
| `strong.txt` | strong swearing |
| `sexual.txt` | sexually explicit terms |
| `insults.txt` | insults and harassment aimed at a person |
| `racism.txt` | racial, ethnic and religious slurs |
| `phobic.txt` | homophobic and transphobic slurs |
| `ableism.txt` | slurs aimed at disabilities |
| `allow.txt` | words that are always fine |
| `common.txt` | the language's most common everyday words, also used to tell languages apart |
| `silly.txt` | the words Replace Silly picks for this language's filtered words |

Any file can be left out.

`allow.txt` holds real words a list entry would otherwise catch, like `scunthorpe` or `niggle`. A line with several words only lets them through together, so `moby dick` allows that phrase while `dick` on its own is still filtered.

A line with a wildcard allows every word with that piece in it: `*szarv*` lets `szarvas` and `rénszarvas` through past `*szar*`. That's for roots that hide inside ordinary words, keep the pieces long enough that they don't cover the bad word itself.

A listed word typed with other accents is a different word. In Hungarian `szár` isn't `szar`, so `száraz` and `császár` pass on their own. Only the accents the language itself uses count, so `shìt` is still `shit`.

`queer` is left out of `phobic.txt` on purpose, it's widely used to describe oneself.

`common.txt` keeps two words from being read as one: `fu ck` is caught, but `pen is` isn't, since `is` is common. Without it, words split by a space aren't joined at all.

Built in: `en` (English, with `en-US`, `en-GB` and `en-AU`), `hu` (Hungarian), `de` (German), `es` (Spanish, with `es-ES`) and `fi` (Finnish, in progress).

In `hu`, `cigány` and `zsidó` are filtered as racism, since they're mostly used as slurs, so neutral mentions are masked too. `mongol` is left out, it's also the word for Mongolian.

Hungarian makes up insults by gluing words together (`lószar`, `kutyafasza`, `seggarc`, `cigánygyerek`), so its hurtful roots are listed as `*root*` and caught inside any word. The ordinary words they hide in (`szarvas`, `faszén`, `baromfi`) are allowed as pieces in `allow.txt`, typed with or without accents. Ordinary words used as insults in a sentence are listed as `te X` phrases (`te gyökér`, `te patkány`, `te kutya`). Animal names people mostly tease with (`ló`, `majom`, `szamár`) aren't, and neither is the `X vagy` form, which is too often meant literally. Compounds are still caught by their roots: `te lóbaszó` is filtered, `te ló` isn't.

In `de`, nouns change with gender and number, so feminine and plural forms are listed on their own (`Idiot`, `Idiotin`, `Idioten`, `Idiotinnen`). Adjective endings are caught with a prefix (`beschissen*` for `beschissene`, `beschissener`, ...), and compounds by their roots (`*fick*`, `arsch*`, `*arsch`, with `*marsch` and `*barsch` allowed for `Vormarsch` and `Flussbarsch`). `ß` and `ss` read the same, and `oe`/`ae`/`ue` spellings of umlauts are listed where they matter (`arschloecher`). Replace Similar words keep the original's gender, so the sentence still reads right: `das Arschloch` becomes `das Ekel`, `die Scheiße` becomes `die Scheibe`. `schwul` and `behindert` are left out on their own, they're also the neutral words, only their insult phrases are listed.

In `es`, Spain (`es-ES`) is the only region so far, Latin American slang isn't listed yet. `hostia`, `polla` and `capullo` are in `es-ES`, elsewhere they're a communion wafer, a hen and a flower bud. Replace Similar words keep the gender and number of the original (`estúpida` becomes `boba`, `malditas` becomes `condenadas`), and use the softened forms Spanish already has (`vete a la mierda` becomes `vete a freír espárragos`, `me importa una mierda` becomes `me importa un pimiento`). `negro` and `gitano` are the everyday words, so only their insult phrases are listed, and `negro` is in `allow.txt` so English's `negro` is decided by the words around it. `retrasado` also means late, so it's only listed as an insult phrase. `coger` isn't listed, it means to take in Spain. `ñ` is read as `n`, so `coño` typed as `cono` is caught, and so is `cono` (cone), except in `cono sur`. Compounds that hide inside ordinary words (`disputa`, `vehículo`) are why `puta` and `culo` are listed as whole words and not as roots.

In `fi`, swearing, sexual terms and insults are listed so far. Most words are listed by their stems (`vittu*`, `*paska*`) so case endings are covered, and `ä` typed as `a` is caught too (`kusipä*` catches `kusipaa`). Don't list a word both ways, `kusipaa*` next to `kusipä*` stops `kusipää` from matching. The English and Spanish words a stem catches (`persevere`, `Perseus`, `piruleta`) are in `allow.txt`.

## Regions

A language with regions has a shared folder and one folder per region. `en` holds what's filtered in all English, `en-US`, `en-GB` and `en-AU` only what's different there.

A word goes in a region only when it's fine, or means something else, in another region: `bloody` and `bugger` are swearing in `en-GB` and `en-AU` but ordinary in `en-US`, `tramp` is an insult in `en-US` and a homeless person elsewhere. A regional word with no innocent meaning anywhere (`wanker`, `gilipollas`) stays in the shared folder. A word filtered everywhere but meaning something else (`pissed` is angry in `en-US`, drunk in `en-GB`) is listed in each region with its own replacements.

`en-GB` in a profile's Languages loads `en` and `en-GB`. Plain `en` loads `en` and every region in its `regions.txt`, the same words profiles had before regions. The Languages list only shows the regions, the other language pickers show the language.

A region is read as its language everywhere else: replacements, silly words and telling languages apart all work on `en`, so `en-GB` and `en-US` never compete over a word. A region's `allow.txt` still counts when other regions are loaded, so it's for phrases (`fag break`), not words another region filters.

To add a region, make a `<language>-<REGION>` folder next to the language, put only the words that differ in it and add its code to the language's `regions.txt`.

## Several languages

Every loaded language is checked on every message, so mixed messages need nothing special: in `ez egy fucking jó game` the English word is filtered, the Hungarian ones are left alone, and `geci du spast` filters both the Hungarian and the German word. A word that's only filtered in one language is filtered whatever language the rest of the message is in.

What needs deciding is a look-alike, a word one language filters and another uses every day: `asz` is Hungarian for ace (`ász`) and an English evasion of `ass`. Each look-alike is settled on its own, by the first of these that tells:

1. **Its letters.** `ász` is spelled with a letter English doesn't use, so it's Hungarian whatever is around it. The letters each language uses are read from its own lists.
2. **Accents typed elsewhere.** When a listed word has accents and someone who types accents elsewhere in the message leaves them out, they meant the other language's word.
3. **The words around it.** Up to four on each side vote, through `common.txt`, `allow.txt` and the other filtered words: `nice asz lol` is English, `van egy asz a kezemben` is Hungarian, `er ist dick` is German and `suck my dick` English. Words common in both (`a`, `is`) don't vote.
4. **The sender's language**, when the call passes one.
5. **The profile's Fallback Language.**
6. Otherwise it's filtered. With the Fallback Language set to None, a lone `asz` is filtered.

### Replacements

A word listed in more than one language (`idióta` in `hu`, `idiota` in `es`) takes its Replace Similar words from the language it's used in, read from its letters and the words around it, then from the sender's language. When that doesn't tell, English is used, then the first language loaded. Silly words come in the same language.

A longer entry wins over a shorter wildcard, so `arschloch => ekel` is used for `Arschloch` even with `arsch*` in the list.

### Where a look-alike goes

- A real word that a list catches by accident, and nobody would type to mean the bad word (`Kafka` read as `cafka`, `geekier` as `geci`): the `allow.txt` of the language whose list catches it. It's then always fine.
- A word that's really both (`asz` and `ass`): the `common.txt` or `allow.txt` of the language it's ordinary in. The rules above then decide.

## Adding a language

Copy the `en` folder, rename it to the language code (`de`, `fr`, ...) and replace the words. A profile loads it once the code is added to its Languages.

Give it a good `common.txt`, a few hundred everyday words with their usual chat forms, and a `silly.txt` with a few harmless words in that language. It's what tells a message in that language from one in another. Then try its everyday words with the other languages loaded, in the profile's Try it box, to find look-alikes.