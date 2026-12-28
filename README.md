# PurrFanity

A free, easy to use profanity filter for Unity, made for [PurrNet](https://purrnet.dev/) and usable in any project. Using Godot? See [PurrFanity-Godot](https://github.com/s1ckboii/PurrFanity-Godot).

```csharp
using PurrFanity;

string clean = Profanity.Filter("what the hell");   // "what the ****"
```

- **Pick what gets filtered.** Words are split into categories (mild swearing, strong swearing, sexual, insults, racism, phobic, ableism). A game for a younger audience ticks everything, another only ticks the slurs.
- **Pick what happens.** Mask with asterisks, swap for a similar clean word, swap for a silly word, or block the whole message. Each category can have its own action.
- **One attribute.** Put `[PurrFiltered]` on a string parameter and it's filtered before the method runs. On PurrNet RPCs that's on the receiving side.
- **Hard to dodge.** Sees through `sh1t`, `$hit`, `fvck`, `shìt`, `shiit`, `fa4g`, `fu|ck`, `f|_|ck`, `ꜰᴜᴄᴋ`, `btch`, `s h i t`, `fu ck` and `5_h1__t`, without flagging `class`, `assassin` or `Scunthorpe`.
- **Your own words.** Add word list assets, or allow words the built-in lists filter.
- **Several languages at once.** English, Hungarian, German and Spanish ship built in, Finnish is on its way. Mixed messages just work, and a word that's fine in one language but filtered in another (`asz` is Hungarian for ace and an English dodge of `ass`) is read in the language of the words around it.
- **Works anywhere.** Made for PurrNet, but the filter needs no networking library at all. Use it for chat, player names, lobby titles, in any Unity project.
- **No garbage on clean text.** Most messages are clean, and checking them allocates nothing.

## Languages

| Language | Code | Regions |
|---|---|---|
| English | `en` | `en-US`, `en-GB`, `en-AU` |
| Hungarian | `hu` | - |
| German | `de` | - |
| Spanish | `es` | `es-ES` |
| Finnish (in progress) | `fi` | - |

New profiles load all of them except Finnish, which is still being written. Some words depend on where the player is from: `bloody` is swearing in the UK and Australia but ordinary in the US. Pick the regions your players are from in the profile's Languages. A region also loads the words its whole language shares, so `en-US` still filters all English swearing and only leaves out words that are fine there.

Anywhere else a language is asked for (sender language, Fallback Language, Custom Silly Words, Word Lists), a region counts as its language: `en-GB` reads as `en`.

Other languages are a folder of text files away, see [Adding a language](#adding-a-language).

## Installation

Open **Window > Package Manager**, click **+**, choose **Add package from git URL...** and paste:

**Latest release:**
```
https://github.com/s1ckboii/PurrFanity-Unity.git?path=Assets/PurrFanity#release
```

**Latest development:**
```
https://github.com/s1ckboii/PurrFanity-Unity.git?path=Assets/PurrFanity#dev
```

PurrFanity then adds [PurrFanity Core](https://github.com/s1ckboii/PurrFanity-Core), the filter and word lists, to your project by itself.

Updating from 0.3.x: if your own scripts use PurrFanity, they show errors until Core is there, and Unity can't add it while there are errors. Add Core's URL once the same way, `#release` or `#dev` to match:
```
https://github.com/s1ckboii/PurrFanity-Core.git#release
```

Requires Unity `2022.3` or newer.

## Filtering text

```csharp
// filtered text, empty if the message is blocked
string clean = Profanity.Filter(message);

// false if the message is blocked
if (!Profanity.TryFilter(message, out string filtered))
    ShowWarning("Please keep it friendly.");

// just checking, for example a player name field
bool bad = Profanity.Contains(playerName);
bool bad2 = Profanity.Contains(playerName, out ProfanityCategory categories);

// everything: filtered text, blocked or not, and each match with its position and category
ProfanityResult result = Profanity.Check(message);
```

Two versions reuse buffers you keep, for code that runs often:

```csharp
// into a StringBuilder you keep, nothing allocated, false if blocked
// TextMeshPro shows it without making a string: label.SetText(_chat)
if (Profanity.TryFilterNonAlloc(message, _chat))
    label.SetText(_chat);

// the same, plus the matches in a list you keep, nothing allocated either
if (Profanity.TryCheckNonAlloc(message, _chat, _matches))
    label.SetText(_chat);
```

Every call takes an optional profile, and after it the sender's language. Without a profile, the default one is used. The language is only needed with more than one, see [Several languages](#several-languages).

## Profiles

A profile decides what is filtered and how. The first time PurrFanity is in a project it creates `Assets/Resources/PurrFanity` with a `Default` profile and a `Custom Words` list. More can be made with **Assets > Create > PurrNet > PurrFanity > Profile**.

| Setting | What it does |
|---|---|
| Enabled | Off lets all text through unchanged |
| Languages | Which built-in languages to load (`en-US`, `en-GB`, `en-AU`, `hu`, `de`, `es-ES` by default). A region also loads the words its language shares. **Add all**, next to the list's size, adds every language and region in the project |
| Fallback Language | Settles a word that's fine in one loaded language and filtered in another when nothing else does, see [Several languages](#several-languages) |
| Categories | Which kinds of words are filtered |
| Action | What happens to a filtered word |
| Category Actions | A different action for some categories, for example mask swearing but block slurs |
| Mask Style | How masked words look, see below |
| Mask Character | The character used by Mask |
| Mask Symbols | The characters the Symbols style cycles through |
| Custom Silly Words | Your own words for Replace Silly, for every language (Any) or for one. A language left out uses its built-in `silly.txt` |
| Detect Evasion | See through digits, symbols and look-alike letters (`fvck`, `azz`, `ƒuck`), symbols drawn as a letter (`\|_\|`, `\|<`) or stuck in between (`fu\|ck`), letters typed three or more times, left out vowels (`btch`), and letters split up by spaces or punctuation |
| Custom Lists | Your own word lists |
| Allowed Words | Words that are always fine, and phrases that are fine together |

The inspector has a **Try it** box at the bottom to test the profile on any text. With more than one language loaded, its Sender Language picks which language the text is sent in.

To make a profile the default, do one of these:

- Name it `Default` and put it in a `Resources/PurrFanity` folder. Any other profile in that folder is used when there is no `Default`.
- Assign it from code: `Profanity.defaultProfile = myProfile;`

With no profile at all, PurrFanity filters every category in the default languages with asterisks.

### Actions

| Action | `what the hell` becomes |
|---|---|
| `Mask` | `what the ****` |
| `ReplaceSimilar` | `what the heck` |
| `ReplaceSilly` | `what the meow` |
| `Block` | the message is rejected |

### Mask styles

| Mask Style | `fuck` becomes |
|---|---|
| `All` | `****` |
| `Vowels` | `f*ck` |
| `KeepFirst` | `f***` |
| `KeepEnds` | `f**k` |
| `Symbols` | `@#$%` |

`Vowels` also hides digits and symbols standing in for letters (`sh1t` becomes `sh*t`). A word with nothing left to hide, like `fvck` with no vowels, falls back to `KeepEnds`.

`ReplaceSimilar` uses the replacements written in the word list and falls back to a silly word for words that have none. If you'd rather mask those, give their categories their own action. Replacements keep the casing of what the player typed (`DAMNED` becomes `DARNED`).

Silly words are picked in the filtered word's language: `what the meow`, `qué minino`, `ezt a cica`. Each built-in language has its own in `silly.txt`. Your own go in the profile's Custom Silly Words, or from code:

```csharp
profile.SillyWords = new[] { "bonk", "beep" };           // every language
profile.SetSillyWords("es", "miau", "minino", "gatito");  // only Spanish words
```

For a word, its language's own words come first, then the ones for every language, then its `silly.txt`.

## The [PurrFiltered] attribute

Put `[PurrFiltered]` on a string parameter and it's filtered before the method body runs:

```csharp
[ServerRpc]
private void SendChat([PurrFiltered] string message)
{
    // message is already filtered here
    ReceiveChat(message);
}
```

It works on any method, networked or not. On a method instead of a parameter it filters every string parameter:

```csharp
[PurrFiltered]
public void SetProfile(string name, string bio) { ... }
```

Options, on either:

```csharp
// force an action, whatever the profile says
[PurrFiltered(action: ProfanityActionOverride.Block)]

// use a profile by name: registered with Profanity.RegisterProfile,
// or an asset with that name in a Resources/PurrFanity folder
[PurrFiltered(profile: "Strict")]
```

A parameter's own `[PurrFiltered]` wins over the method's.

When the text is blocked the body does not run, and `Profanity.onCallBlocked` is raised so you can tell the player:

```csharp
Profanity.onCallBlocked += call =>
{
    Debug.Log($"{call.method} was blocked: {call.result.categories}");
};
```

`call.result.matches` is a list reused by the next blocked call, so copy what you need to keep.

A blocked method that returns a value returns `default`. A blocked `Task` or `Task<T>` returns an already completed task.

### RPCs

With PurrNet the filter runs where the RPC is received, so on the server for a `ServerRpc`, and a modified client can't skip it.

Other networking libraries move RPC bodies around in their own way, so there the filter may run on the sending side instead. Filter inside the RPC to be sure it runs where it's received:

```csharp
void CmdSendChat(string message)
{
    if (!Profanity.TryFilter(message, out message))
        return; // blocked
}
```

## Streamer mode

Filtering that only some players want, like a streamer mode, has to happen on each player's own machine. Make a profile for it, say `Streamer` in `Resources/PurrFanity`, and filter where messages arrive on the clients:

```csharp
[PurrFiltered(profile: "Streamer")]
[ObserversRpc]
private void ReceiveChat(string sender, string message) { ... }
```

Then switch it with the player's setting:

```csharp
Profanity.GetProfile("Streamer").Enabled = settings.streamerMode;
```

A profile that's turned off lets text through unchanged, and flipping it costs nothing.

Rules every player should get, like blocking slurs, still belong on the server, on the `ServerRpc` that receives the message.

## Your own words

Create a list with **Assets > Create > PurrNet > PurrFanity > Word List**, type one entry per line, and add it to a profile's Custom Lists. Long lists can live in text files assigned to the same asset.

```
# comments start with a hash
noob
noob => newcomer, beginner
smurf*
*hax
*cheat*
git gud
```

| Entry | Matches |
|---|---|
| `word` | that whole word only |
| `word => a, b` | same, with replacements for Replace Similar |
| `word*` | words starting with it |
| `*word` | words ending with it |
| `*word*` | words containing it |
| `two words` | the words in sequence |

Write each word once, in plain lowercase. Case, accents, `1337` spelling and stretched letters are handled by the filter.

## Words that depend on context

Some listed words are fine in the right company. An allowed entry with several words only lets them through together, in that order:

```
moby dick
homo sapiens
tit for tat
```

`I read Moby Dick` is left alone, `you dick` is still filtered. The built-in English list ships with a set of these in `allow.txt`, and a profile's Allowed Words takes them too:

```csharp
profile.AllowWord("hell yeah");
```

Allowed phrases are matched as written (case, accents and punctuation between the words are ignored), so `moby d1ck` is still filtered.

## Several languages

Every loaded language is checked on every message, so mixed messages work as they are:

```
ez egy fucking jó game     ->  ez egy ******* jó game
this game is kurva jó      ->  this game is ***** jó
```

Some words are fine in one language and filtered in another. `asz` is the Hungarian `ász` (ace) typed without its accent, and an English way to dodge `ass`. Those are read in the language of the message:

```
van egy asz a kezemben     ->  van egy asz a kezemben
nice asz lol               ->  nice *** lol
kiss my ász                ->  kiss my ász
```

A word listed in more than one language takes Replace Similar's replacement from the language it's used in, read from its letters and the words around it, then from the sender's language. When that doesn't tell, English is used, then the first language loaded:

```
eres una idiota            ->  eres una papanatas
idióta vagy                ->  buta vagy
```

When the message doesn't tell, like a lone `asz`, the sender's language decides, then the profile's Fallback Language (English by default). Set to None, the word is filtered. Pass the sender's language when you have it, for example the language their game is set to:

```csharp
string clean = Profanity.Filter(message, language: sender.language);   // "en", "hu", "en-US" reads as en
```

A Word List asset can have a language too. Leave it empty and its words are filtered in every message.

How it decides, and how to find look-alikes when adding a language, is in [WordLists.md](https://github.com/s1ckboii/PurrFanity-Core/blob/release/Documentation~/WordLists.md#several-languages).

## Adding a language

The built-in lists live in [PurrFanity Core](https://github.com/s1ckboii/PurrFanity-Core), so a new language works in every engine at once. To add one, copy the `en` folder in `Runtime/Resources/PurrFanity/WordLists/`, rename it to the language code, delete its `regions.txt`, replace the words, try them in a profile's Try it and open a pull request against Core's `dev`. The list format and files are described in [WordLists.md](https://github.com/s1ckboii/PurrFanity-Core/blob/release/Documentation~/WordLists.md).

A profile loads a language once its code is added to the profile's Languages. To add a region, see [Regions](https://github.com/s1ckboii/PurrFanity-Core/blob/release/Documentation~/WordLists.md#regions).

## Performance

- Clean text allocates nothing on any call: buffers are reused and the original string is returned as is. That includes `[PurrFiltered]` calls.
- Text with a match allocates only what the call hands back. `Filter` makes the filtered string and nothing else, `Contains` makes nothing, `TryFilterNonAlloc` and `TryCheckNonAlloc` write into your `StringBuilder` and list and make nothing either.

| Call | Clean | `BITCH` | 3 matches | Blocked |
|---|---|---|---|---|
| `Filter`, `TryFilter` | 0 B | 40 B | 112 B | 0 B |
| `TryFilterNonAlloc` | 0 B | 0 B | 0 B | 0 B |
| `Contains`, `Contains(out categories)` | 0 B | 0 B | 0 B | 0 B |
| `Check` | 0 B | 88 B | 208 B | 48 B |
| `TryCheckNonAlloc` | 0 B | 0 B | 0 B | 0 B |
| `[PurrFiltered]` | 0 B | 40 B | 112 B | 0 B |

3 matches is `this fucking game is shit and you are a bitch lol`. Measured per call in a Unity 6.7 release build (CoreCLR, .NET 10) with every built-in language loaded. The Mono Editor allocates within a few bytes of this.

- In that build a call takes about 3 to 12 µs on a short message and about 30 µs on a long one. The Editor takes about half again as long.
- A profile loads its word lists the first time it's used, and again after a setting other than Enabled changes, on the main thread. After that, filtering is safe from any thread. To load ahead of time, for example on a loading screen, call `profile.Rebuild()`.
- Loading is light on the GC too. The words are kept in a few flat arrays instead of an object per letter, the lists are read in place without cutting them into strings, and every table is sized once up front. Loading every built-in language allocates about 620 KB once and keeps about 470 KB of it for the lists. The list files are unloaded once read.
- `[PurrFiltered]` is added at compile time, so there's no reflection while the game runs.

## Good to know

- Matching is on whole words by default, which is what keeps `class` and `assassin` clean. Use wildcards sparingly, and only for stems that do not appear inside ordinary words.
- Words glued together, like player names, are only partly covered. Strong words are caught anywhere (`xXbitchXx`, `ShitLord99`), but words that are also part of ordinary words (`dick` in `Dickens`, `ass` in `class`) are only caught on their own, so `BigDick420` or `AssMaster` get through.
- A word split up by spaces (`fu ck`, `f u ck`) is caught when no piece is filtered on its own or is a common word, so `pen is` stays clean. Up to four pieces are joined, and three or four only when one of them is a letter or two.
- Real words with double letters that would read as a stretched bad word (`Shiite`, `assess`) are in `allow.txt`.
- Left out vowels only count for words of five letters or more, with at least four letters typed and no vowels: `btch` is caught, `cnt` is not (it's short for count).
- The built-in lists are a starting point, not a guarantee. Some entries are ordinary words in other contexts, use Allowed Words to let them through, alone or as part of a phrase.
- The filter does not judge intent: it cannot tell an insult aimed at someone from the same word used innocently, beyond the allowed phrases.

## Changelog

What changed in each version is in [CHANGELOG.md](Assets/PurrFanity/CHANGELOG.md).

## Credits

The people who helped are in [CREDITS.md](CREDITS.md), and the word list contributors in [Core's credits](https://github.com/s1ckboii/PurrFanity-Core/blob/release/CREDITS.md).

## License

MIT, see [LICENSE](LICENSE).