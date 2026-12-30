# PurrFanity

A free, easy to use profanity filter for Unity, made for [PurrNet](https://purrnet.dev/) and usable in any project. Also for Godot: [PurrFanity-Godot](https://github.com/s1ckboii/PurrFanity-Godot), and Unreal: [PurrFanity-Unreal](https://github.com/s1ckboii/PurrFanity-Unreal).

```csharp
using PurrFanity;

string clean = Profanity.Filter("what the hell");   // "what the ****"
```

- **Pick what gets filtered.** Words are split into categories: mild swearing, strong swearing, sexual, insults, racism, phobic and ableism. A game for a younger audience ticks everything, another only ticks the slurs.
- **Pick what happens.** Mask with asterisks, swap for a similar clean word, swap for a silly word, or block the whole message. Each category can have its own action.
- **One attribute.** Put `[PurrFiltered]` on a string parameter and it's filtered before the method runs. On PurrNet RPCs that's on the receiving side.
- **Hard to dodge.** Sees through `sh1t`, `$hit`, `fvck`, `shìt`, `shiit`, `fa4g`, `fu|ck`, `f|_|ck`, `ꜰᴜᴄᴋ`, `btch`, `s h i t`, `fu ck` and `5_h1__t`, without flagging `class`, `assassin` or `Scunthorpe`.
- **Several languages at once.** Mixed messages just work, and a word that's fine in one language but filtered in another is read in the language of the words around it.
- **Your own words**, and your own languages, as plain text.
- **Works anywhere.** The filter needs no networking library. Use it for chat, player names and lobby titles in any Unity project.
- **No garbage on clean text.** Most messages are clean, and checking them allocates nothing.

## Languages

| Language | Code | Regions |
|---|---|---|
| English | `en` | `en-US`, `en-GB`, `en-AU` |
| Hungarian | `hu` | - |
| German | `de` | - |
| Spanish | `es` | `es-ES` |
| Finnish (in progress) | `fi` | - |

New profiles load all of them except Finnish. Some words depend on where the player is from: `bloody` is swearing in the UK and Australia but ordinary in the US. A region also loads the words its whole language shares, so `en-US` still filters all English swearing and only leaves out words that are fine there.

Anywhere else a language is asked for (sender language, Fallback Language, Custom Silly Words, Word Lists), a region counts as its language: `en-GB` reads as `en`.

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

PurrFanity then adds [PurrFanity Core](https://github.com/s1ckboii/PurrFanity-Core), the filter and the word lists, to your project by itself. Requires Unity `2022.3` or newer.

### Updating from 0.3.x

If your own scripts use PurrFanity, they show errors until Core is there, and Unity can't add it while there are errors. Add Core's URL once the same way, with `#release` or `#dev` to match:

```
https://github.com/s1ckboii/PurrFanity-Core.git#release
```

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
// into a StringBuilder you keep, false if blocked
// TextMeshPro shows it without making a string
if (Profanity.TryFilterNonAlloc(message, _chat))
    label.SetText(_chat);

// the same, plus the matches in a list you keep
if (Profanity.TryCheckNonAlloc(message, _chat, _matches))
    label.SetText(_chat);
```

Every call takes an optional profile, and after it the sender's language. Without a profile, the default one is used. The language only matters with more than one loaded, see [Several languages](#several-languages).

## Profiles

A profile decides what is filtered and how. The first time PurrFanity is in a project it creates `Assets/Resources/PurrFanity` with a `Default` profile and a `Custom Words` list. More can be made with **Assets > Create > PurrNet > PurrFanity > Profile**.

| Setting | What it does |
|---|---|
| Enabled | Off lets all text through unchanged |
| Languages | Which languages to load. A region also loads the words its language shares. **Add all**, next to the list's size, adds every language and region in the project |
| Fallback Language | Settles a word that's fine in one loaded language and filtered in another when nothing else does, see [Several languages](#several-languages) |
| Categories | Which kinds of words are filtered |
| Action | What happens to a filtered word |
| Category Actions | A different action for some categories, for example mask swearing but block slurs |
| Mask Style | How masked words look, see below |
| Mask Character | The character used by Mask |
| Mask Symbols | The characters the Symbols style cycles through |
| Custom Silly Words | Your own words for Replace Silly, for every language (Any) or for one |
| Detect Evasion | See through the tricks in [What gets caught](#what-gets-caught) |
| Custom Lists | Your own word lists |
| Allowed Words | Words that are always fine, and phrases that are fine together |

The inspector has a **Try it** box at the bottom to test the profile on any text. With more than one language loaded, its Sender Language picks which language the text is sent in.

The default profile is the one named `Default` in a `Resources/PurrFanity` folder, else any other profile there, else a built-in one that masks every category in the default languages. Code can set it too:

```csharp
Profanity.defaultProfile = myProfile;
```

Other profiles are found by name: `Profanity.GetProfile("Streamer")` returns one registered with `Profanity.RegisterProfile("Streamer", profile)`, or the asset named `Streamer` in a `Resources/PurrFanity` folder.

A profile loads its word lists the first time it's used, and again after a setting other than Enabled changes. To load ahead of time, for example on a loading screen, call `profile.Rebuild()`.

### Actions

| Action | `what the hell` becomes |
|---|---|
| `Mask` | `what the ****` |
| `ReplaceSimilar` | `what the heck` |
| `ReplaceSilly` | `what the meow` |
| `Block` | the message is rejected |

`ReplaceSimilar` uses the replacements written in the word list, and a silly word for words that have none. Give a category its own action if you'd rather mask those. Replacements keep the casing of what the player typed: `DAMNED` becomes `DARNED`.

### Mask styles

| Mask Style | `fuck` becomes |
|---|---|
| `All` | `****` |
| `Vowels` | `f*ck` |
| `KeepFirst` | `f***` |
| `KeepEnds` | `f**k` |
| `Symbols` | `@#$%` |

`Vowels` also hides digits and symbols standing in for letters: `sh1t` becomes `sh*t`. A word with nothing left to hide, like `fvck`, falls back to `KeepEnds`.

### Silly words

Silly words are picked in the filtered word's language: `what the meow`, `qué minino`, `ezt a cica`. Each built-in language has its own in `silly.txt`. Your own go in the profile's Custom Silly Words, or from code:

```csharp
profile.SillyWords = new[] { "bonk", "beep" };           // every language
profile.SetSillyWords("es", "miau", "minino", "gatito");  // only Spanish words
```

For a word, its language's own silly words come first, then the ones for every language, then its `silly.txt`.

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

It works on any method, networked or not. On a method it filters every string parameter:

```csharp
[PurrFiltered]
public void SetProfile(string name, string bio) { ... }
```

Options, on either:

```csharp
// force an action, whatever the profile says
[PurrFiltered(action: ProfanityActionOverride.Block)]

// use a profile by name, see Profiles
[PurrFiltered(profile: "Strict")]
```

A parameter's own `[PurrFiltered]` wins over the method's.

When the text is blocked the body doesn't run, and `Profanity.onCallBlocked` is raised so you can tell the player:

```csharp
Profanity.onCallBlocked += call =>
{
    Debug.Log($"{call.method} was blocked: {call.result.categories}");
};
```

A blocked method that returns a value returns `default`, a blocked `Task` or `Task<T>` an already completed task. `call.result.matches` is reused by the next blocked call, so copy what you need to keep.

The filter is added to the method when Unity compiles, so it runs however the method is called, with no reflection while the game runs.

## Multiplayer

Filter where a message is received, so a modified client can't skip it. With PurrNet, `[PurrFiltered]` on an RPC does that: it runs on the server for a `ServerRpc`.

Other networking libraries move RPC bodies around in their own way, so there the attribute may run on the sending side. Filter inside the RPC instead:

```csharp
void CmdSendChat(string message)
{
    if (!Profanity.TryFilter(message, out message))
        return; // blocked
}
```

### Streamer mode

Filtering only some players want, like a streamer mode, happens on each player's own machine. Make a profile for it, say `Streamer` in `Resources/PurrFanity`, and filter where messages arrive on the clients:

```csharp
[PurrFiltered(profile: "Streamer")]
[ObserversRpc]
private void ReceiveChat(string sender, string message) { ... }
```

Then switch it with the player's setting:

```csharp
Profanity.GetProfile("Streamer").Enabled = settings.streamerMode;
```

A profile that's turned off lets text through unchanged, and flipping it costs nothing. Rules every player should get, like blocking slurs, still belong on the server.

## Your own words

Create a list with **Assets > Create > PurrNet > PurrFanity > Word List**, type one entry per line, and add it to a profile's Custom Lists. Long lists can live in text files assigned to the same asset. A list can have a language, empty filters its words in every message.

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

A whole language of your own goes in `Assets/Resources/PurrFanity/WordLists/<code>/`, as `.txt` files in [the word list format](https://github.com/s1ckboii/PurrFanity-Core/blob/release/Documentation~/WordLists.md) with Core's file names (`strong.txt`, `insults.txt`, `allow.txt`...). It shows up in the Languages list like a built-in one.

### Words that depend on context

Some listed words are fine in the right company. An allowed entry with several words only lets them through together, in that order:

```
moby dick
homo sapiens
tit for tat
```

`I read Moby Dick` is left alone, `you dick` is still filtered. The built-in English `allow.txt` has a set of these, and a profile's Allowed Words takes them too:

```csharp
profile.AllowWord("hell yeah");
```

Allowed phrases ignore case, accents and punctuation between the words, but not other spellings: `moby d1ck` is still filtered.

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

When the message doesn't tell, like a lone `asz`, the sender's language decides, then the profile's Fallback Language (English by default). Set to None, the word is filtered. Pass the sender's language when you have it, for example the language their game is set to:

```csharp
string clean = Profanity.Filter(message, language: sender.language);   // "en", "hu", "en-US" reads as en
```

A word listed in more than one language takes Replace Similar's replacement from the language it's used in, then the sender's, then English, then the first language loaded:

```
eres una idiota            ->  eres una papanatas
idióta vagy                ->  buta vagy
```

How it decides is in [WordLists.md](https://github.com/s1ckboii/PurrFanity-Core/blob/release/Documentation~/WordLists.md#several-languages).

## What gets caught

- **Whole words.** A listed word matches on its own, which keeps `class`, `assassin` and `Scunthorpe` clean. Wildcards (`word*`) match inside other words, so they're for stems that don't show up in ordinary words.
- **Look-alikes.** Digits and symbols (`sh1t`, `$hit`, `a$$`), letters from other alphabets (`ꜰᴜᴄᴋ`, `ƒuck`), accents (`shìt`), symbols drawn as a letter (`f|_|ck`) or stuck in between (`fu|ck`), and letters typed three or more times (`shiiit`).
- **Left out vowels**, on words of five letters or more with at least four typed: `btch` is caught, `cnt` isn't, it's short for count.
- **Split words.** `s h i t` and `s.h.i.t` are caught. A word split into pieces (`fu ck`, `f u ck`) is caught when no piece is a common or filtered word on its own, so `pen is` stays clean. Up to four pieces join, three or four only with a piece of one or two letters.
- **Glued words**, like player names. Strong words are caught anywhere (`xXbitchXx`, `ShitLord99`), words that are also part of ordinary words only on their own: `dick` in `Dickens`, `ass` in `class`. So `BigDick420` gets through.
- **Real words that look stretched**, like `Shiite` or `assess`, are in `allow.txt`.

With Detect Evasion off, only words typed as listed are caught, case and accents aside. The built-in lists are a starting point: some entries are ordinary words somewhere, which Allowed Words lets through. The filter reads words, not intent, so it can't tell an insult from the same word used innocently beyond allowed phrases.

## Adding a language

The built-in lists live in [PurrFanity Core](https://github.com/s1ckboii/PurrFanity-Core), so a language added there works in every engine. Copy the `en` folder in `Runtime/Resources/PurrFanity/WordLists/`, rename it to the language code, delete its `regions.txt`, replace the words, try them in a profile's Try it, and open a pull request against Core's `dev`. The files are described in [WordLists.md](https://github.com/s1ckboii/PurrFanity-Core/blob/release/Documentation~/WordLists.md), regions in [Regions](https://github.com/s1ckboii/PurrFanity-Core/blob/release/Documentation~/WordLists.md#regions).

## Performance

Clean text allocates nothing on any call: buffers are reused and the original string is returned as is. Text with a match allocates only what the call hands back.

| Call | Clean | `BITCH` | 3 matches | Blocked |
|---|---|---|---|---|
| `Filter`, `TryFilter` | 0 B | 40 B | 112 B | 0 B |
| `TryFilterNonAlloc` | 0 B | 0 B | 0 B | 0 B |
| `Contains`, `Contains(out categories)` | 0 B | 0 B | 0 B | 0 B |
| `Check` | 0 B | 88 B | 208 B | 48 B |
| `TryCheckNonAlloc` | 0 B | 0 B | 0 B | 0 B |
| `[PurrFiltered]` | 0 B | 40 B | 112 B | 0 B |

3 matches is `this fucking game is shit and you are a bitch lol`. Measured per call in a Unity 6.7 release build (CoreCLR, .NET 10) with every built-in language loaded. The Mono Editor allocates within a few bytes of this.

- A call takes about 3 to 12 µs on a short message and about 30 µs on a long one in that build, about half again as long in the Editor.
- Loading every built-in language allocates about 620 KB once and keeps about 470 KB. The words are kept in a few flat arrays, the list files are read in place and unloaded once read.
- After loading, filtering is safe from any thread.

## Changelog

What changed in each version is in [CHANGELOG.md](Assets/PurrFanity/CHANGELOG.md).

## Credits

The people who helped are in [CREDITS.md](CREDITS.md), and the word list contributors in [Core's credits](https://github.com/s1ckboii/PurrFanity-Core/blob/release/CREDITS.md).

## License

MIT, see [LICENSE](LICENSE).
