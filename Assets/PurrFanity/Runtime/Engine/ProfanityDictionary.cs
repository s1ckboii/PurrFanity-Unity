using System;
using System.Collections.Generic;
using System.Text;

namespace PurrFanity
{
    internal enum MatchKind
    {
        Exact,
        Prefix,
        Suffix,
        Contains
    }

    internal sealed class ProfanityEntry
    {
        public string word;
        public ProfanityCategory category;
        public string[] replacements;
        public MatchKind kind;

        // Bit of the language the word came from, 0 for lists without one
        public uint language;
        public string languageCode;

        // Spelled with letters that only some languages use (ász)
        public bool special;

        // The same word listed in another language (idióta in hu, idiota in es), in load order
        public ProfanityEntry sibling;

        public bool anchoredStart => kind == MatchKind.Exact || kind == MatchKind.Prefix;
        public bool anchoredEnd => kind == MatchKind.Exact || kind == MatchKind.Suffix;
    }

    // An allowed *piece* of a word, for roots that show up inside ordinary words (szarvas)
    internal struct AllowedPiece
    {
        public string letters;
        public bool start;
        public bool end;
        public uint languages;
    }

    // One character of checked text, with the letters it could stand for
    internal struct Glyph
    {
        public char letter;

        // Special characters or numbers can be used to evade filters, like "b4stard" or "sh1t"
        public string alternates;

        // Runs of two or more count as stretched letters
        public int run;

        // A symbol that may just be stuck in between letters: fu|ck, fu$ck
        public bool filler;
    }

    // Phrases are stored as letter runs, so "fuuuccck" still matches "fuck"
    internal sealed class ProfanityPhrase
    {
        public ProfanityEntry entry;
        // Hi Xu, remember my string[][] in lhud? ..Am sorry for the pain I caused you, I WILL do it over and over.
        public char[][] letters;
        public int[][] counts;
    }

    // Folded words in one flat table, so neither adding nor looking up allocates and the GC has nothing to walk
    internal sealed class FoldedWords
    {
        private const int Empty = 0;

        private int[] _slots = Array.Empty<int>();
        private int[] _starts = Array.Empty<int>();
        private int[] _lengths = Array.Empty<int>();

        private uint[] _hashes = Array.Empty<uint>();
        private uint[] _languages = Array.Empty<uint>();

        private char[] _pool = Array.Empty<char>();
        
        private int _poolLength;

        public int Count { get; private set; }

        public void Reserve(int words, int characters)
        {
            if (words > _hashes.Length)
            {
                int size = Math.Max(words, _hashes.Length * 2);
                Array.Resize(ref _hashes, size);
                Array.Resize(ref _starts, size);
                Array.Resize(ref _lengths, size);
                Array.Resize(ref _languages, size);
            }

            if (characters > _pool.Length)
                Array.Resize(ref _pool, Math.Max(characters, _pool.Length * 2));

            if (words * 2 > _slots.Length)
                Rehash(NextPowerOfTwo(Math.Max(64, words * 2)));
        }

        public void Add(string text, int start, int end, uint languages)
        {
            if (end <= start)
                return;

            uint hash = Hash(text, start, end);
            int slot = FindSlot(hash, text, start, end);

            if (slot >= 0 && _slots[slot] != Empty)
            {
                _languages[_slots[slot] - 1] |= languages;
                return;
            }

            int length = end - start;
            Reserve(Count + 1, _poolLength + length);

            slot = FindSlot(hash, text, start, end);

            for (var i = 0; i < length; i++)
                _pool[_poolLength + i] = TextNormalizer.Fold(text[start + i]);

            _hashes[Count] = hash;
            _starts[Count] = _poolLength;
            _lengths[Count] = length;
            _languages[Count] = languages;
            _poolLength += length;
            Count++;
            _slots[slot] = Count;
        }

        // The languages the word is listed for, 0 when it isn't
        public uint Find(string text, int start, int end)
        {
            if (Count == 0 || end <= start)
                return 0;

            int slot = FindSlot(Hash(text, start, end), text, start, end);
            return slot >= 0 && _slots[slot] != Empty ? _languages[_slots[slot] - 1] : 0;
        }

        public void Clear()
        {
            Array.Clear(_slots, 0, _slots.Length);
            Count = 0;
            _poolLength = 0;
        }

        // The word's slot, or the free one it would go in, -1 with no table yet
        private int FindSlot(uint hash, string text, int start, int end)
        {
            if (_slots.Length == 0)
                return -1;

            int mask = _slots.Length - 1;
            int slot = (int)(hash & (uint)mask);

            while (_slots[slot] != Empty)
            {
                int word = _slots[slot] - 1;

                if (_hashes[word] == hash && SameWord(word, text, start, end))
                    return slot;

                slot = (slot + 1) & mask;
            }

            return slot;
        }

        private void Rehash(int size)
        {
            _slots = new int[size];
            int mask = size - 1;

            for (var word = 0; word < Count; word++)
            {
                int slot = (int)(_hashes[word] & (uint)mask);

                while (_slots[slot] != Empty)
                    slot = (slot + 1) & mask;

                _slots[slot] = word + 1;
            }
        }

        private bool SameWord(int word, string text, int start, int end)
        {
            if (_lengths[word] != end - start)
                return false;

            int at = _starts[word];

            for (var i = 0; i < _lengths[word]; i++)
            {
                if (_pool[at + i] != TextNormalizer.Fold(text[start + i]))
                    return false;
            }

            return true;
        }

        private static uint Hash(string text, int start, int end)
        {
            uint hash = 2166136261; // FNV-1a again

            for (var i = start; i < end; i++)
                hash = (hash ^ TextNormalizer.Fold(text[i])) * 16777619;

            return hash;
        }

        private static int NextPowerOfTwo(int value)
        {
            int power = 1;

            while (power < value)
                power <<= 1;

            return power;
        }
    }

    // Letters as indexes into flat arrays instead of an object per letter
    internal sealed class Trie
    {
        public const int Root = 0;
        public const int None = -1;

        public char[] letters = Array.Empty<char>();
        public int[] firstChild = Array.Empty<int>();
        public int[] nextSibling = Array.Empty<int>();

        // Head of the node's entry chain, None when no word ends here
        public int[] firstEntry = Array.Empty<int>();
        public int count;

        public Trie()
        {
            Reserve(64);
            Clear();
        }

        public bool HasChildren(int node)
        {
            return firstChild[node] != None;
        }

        public bool IsEmpty => firstChild[Root] == None;

        public int Child(int node, char letter)
        {
            for (var child = firstChild[node]; child != None; child = nextSibling[child])
            {
                if (letters[child] == letter)
                    return child;
            }

            return None;
        }

        public int GetOrAdd(int node, char letter)
        {
            int child = Child(node, letter);

            if (child != None)
                return child;

            Reserve(count + 1);
            child = count++;
            letters[child] = letter;
            firstChild[child] = None;
            firstEntry[child] = None;
            nextSibling[child] = firstChild[node];
            firstChild[node] = child;
            return child;
        }

        public void Reserve(int nodes)
        {
            if (nodes <= letters.Length)
                return;

            int size = Math.Max(nodes, letters.Length * 2);
            Array.Resize(ref letters, size);
            Array.Resize(ref firstChild, size);
            Array.Resize(ref nextSibling, size);
            Array.Resize(ref firstEntry, size);
        }

        public void Clear()
        {
            count = 1;
            letters[Root] = '\0';
            firstChild[Root] = None;
            nextSibling[Root] = None;
            firstEntry[Root] = None;
        }
    }

    /// <summary>
    /// Compiled words a filter looks for.
    /// </summary>
    public sealed class ProfanityDictionary
    {
        // Cap on steps/match, so no text can make it slow
        private const int MaxSteps = 1024;

        // Left out vowels (btch) only count on longer words with enough letters typed
        private const int SkipMinWord = 5;
        private const int SkipMinTyped = 4;
        private const string Vowels = "aeiou";

        private struct Search
        {
            public Trie trie;
            public Glyph[] glyphs;
            public int count;
            public bool tolerant;
            public int budget;
        }

        private struct Step
        {
            public int node;
            public int position;
            public int depth;
            public int skipped;
            public bool justSkipped;
            public bool typedVowel;
        }

        private readonly Trie _anchored = new Trie();
        private readonly Trie _floating = new Trie();

        // Every word, the tries point in with chains through _entryNext
        private ProfanityEntry[] _entries = new ProfanityEntry[64];
        private int[] _entryNext = new int[64];
        private int _entryCount;

        private readonly Dictionary<char, List<ProfanityPhrase>> _phrases = new Dictionary<char, List<ProfanityPhrase>>();
        private readonly FoldedWords _allowed = new FoldedWords();
        private readonly FoldedWords _common = new FoldedWords();
        private readonly Dictionary<char, List<string[]>> _allowedPhrases = new Dictionary<char, List<string[]>>();
        private int _allowedPhraseCount;
        private readonly List<AllowedPiece> _allowedPieces = new List<AllowedPiece>();
        private readonly List<string> _languages = new List<string>();

        // Letters past ASCII and the languages whose words use them (ő, ű: hu)
        private readonly Dictionary<char, uint> _letters = new Dictionary<char, uint>();

        // Reused while adding, so adding words leaves no garbage behind
        private char[] _buildLetters = new char[64];
        private int _buildLetterCount;
        private readonly List<int> _buildParts = new List<int>();
        private char[] _chars = new char[64];
        private readonly StringBuilder _builder = new StringBuilder();

        // Words allowed or added without a language count for all of them
        internal const uint AnyLanguage = uint.MaxValue;

        // One bit each, the last one would read as AnyLanguage
        private const int MaxLanguages = 31;

        public int Count { get; private set; }
        public int AllowedCount => _allowed.Count + _allowedPhraseCount;

        /// <summary>
        /// Codes of the languages words were added for, like en and hu.
        /// </summary>
        public IReadOnlyList<string> Languages => _languages;

        internal bool HasPhrases => _phrases.Count > 0;
        internal bool HasAllowedPhrases => _allowedPhraseCount > 0;
        internal bool HasCommon => _common.Count > 0;

        // Telling languages apart only matters with two or more
        internal bool HasLanguages => _languages.Count > 1;

        // Each language's silly.txt, by language index
        private readonly List<string>[] _silly = new List<string>[MaxLanguages];
        private readonly string[][] _sillyArrays = new string[MaxLanguages][];

        /// <summary>
        /// Adds a word Replace Silly can pick for words of this language.
        /// </summary>
        public void AddSilly(string word, string language)
        {
            if (!string.IsNullOrWhiteSpace(word))
                AddSilly(word, 0, word.Length, language);
        }

        internal void AddSilly(string text, int start, int end, string language)
        {
            Trim(text, ref start, ref end);
            uint bit = LanguageBit(language);

            if (start >= end || bit == 0)
                return;

            int index = BitIndex(bit);
            var words = _silly[index] ??= new List<string>();
            words.Add(text.Substring(start, end - start));
            _sillyArrays[index] = null;
        }

        /// <summary>
        /// The silly words of a language, empty when it has none.
        /// </summary>
        public IReadOnlyList<string> GetSillyWords(string language)
        {
            return SillyWords(FindLanguage(language)) ?? (IReadOnlyList<string>)Array.Empty<string>();
        }

        // Made once on first use, then shared
        internal string[] SillyWords(uint language)
        {
            if (language == 0 || language == AnyLanguage)
                return null;

            int index = BitIndex(language);

            if (index >= MaxLanguages || _silly[index] == null || _silly[index].Count == 0)
                return null;

            return _sillyArrays[index] ??= _silly[index].ToArray();
        }

        // en for en-US, null for words without a language
        internal string LanguageCode(uint language)
        {
            if (language == 0 || language == AnyLanguage)
                return null;

            int index = BitIndex(language);
            return index < _languages.Count ? _languages[index] : null;
        }

        /// <summary>
        /// Makes room up front for this much word list text, so loading never regrows a table and leaves no garbage.
        /// Pass the lengths of the filtered word lists, the common lists and the allow lists.
        /// </summary>
        public void Reserve(int wordCharacters, int commonCharacters = 0, int allowedCharacters = 0)
        {
            // Rough shares, measured on the built-in lists: a node per four characters, an entry per eight
            if (wordCharacters > 0)
            {
                _anchored.Reserve(_anchored.count + wordCharacters / 4);
                _floating.Reserve(_floating.count + wordCharacters / 24);
                ReserveEntries(_entryCount + wordCharacters / 8);
            }

            if (commonCharacters > 0)
                _common.Reserve(_common.Count + commonCharacters / 5, commonCharacters);

            if (allowedCharacters > 0)
                _allowed.Reserve(_allowed.Count + allowedCharacters / 6, allowedCharacters);
        }

        private void ReserveEntries(int entries)
        {
            if (entries <= _entries.Length)
                return;

            int size = Math.Max(entries, _entries.Length * 2);
            Array.Resize(ref _entries, size);
            Array.Resize(ref _entryNext, size);
        }

        /// <summary>
        /// Adds a word, a word* / *word / *word* wildcard, or a phrase with spaces in it.
        /// </summary>
        public bool Add(string pattern, ProfanityCategory category, params string[] replacements)
        {
            return Add(pattern, category, null, replacements);
        }

        /// <summary>
        /// Adds a word, a word* / *word / *word* wildcard, or a phrase with spaces in it. Language specific.
        /// </summary>
        public bool Add(string pattern, ProfanityCategory category, string language, string[] replacements)
        {
            return pattern != null && Add(pattern, 0, pattern.Length, category, language, replacements);
        }

        // The pattern is text[start..end], so a list is read without cutting it into strings
        internal bool Add(string text, int start, int end, ProfanityCategory category, string language, string[] replacements)
        {
            Trim(text, ref start, ref end);

            if (start >= end)
                return false;

            bool leading = text[start] == '*';
            bool trailing = end - start > 1 && text[end - 1] == '*';

            while (start < end && text[start] == '*')
                start++;

            while (end > start && text[end - 1] == '*')
                end--;

            Trim(text, ref start, ref end);

            _buildLetterCount = 0;
            _buildParts.Clear();

            bool inPart = false;
            for (var i = start; i < end; i++)
            {
                var letter = TextNormalizer.Fold(text[i]);

                if (!char.IsLetterOrDigit(letter))
                {
                    inPart = false;
                    continue;
                }

                if (!inPart)
                {
                    _buildParts.Add(_buildLetterCount);
                    inPart = true;
                }

                if (_buildLetterCount == _buildLetters.Length)
                    Array.Resize(ref _buildLetters, _buildLetters.Length * 2);

                _buildLetters[_buildLetterCount++] = letter;
            }

            if (_buildParts.Count == 0)
                return false;

            if (replacements != null && replacements.Length == 0)
                replacements = null;

            uint bit = LanguageBit(language);
            NoteLetters(text, start, end, bit);

            var entry = new ProfanityEntry
            {
                word = Lowercase(text, start, end),
                category = category,
                replacements = replacements,
                language = bit,
                languageCode = bit != 0 ? _languages[BitIndex(bit)] : null,
                special = HasSpecialLetter(text, start, end)
            };

            if (_buildParts.Count == 1)
            {
                entry.kind = leading ? (trailing ? MatchKind.Contains : MatchKind.Suffix) : (trailing ? MatchKind.Prefix : MatchKind.Exact);
                Insert(entry.anchoredStart ? _anchored : _floating, entry);
            }
            else
            {
                entry.kind = MatchKind.Exact;

                var phrase = new ProfanityPhrase
                {
                    entry = entry,
                    letters = new char[_buildParts.Count][],
                    counts = new int[_buildParts.Count][]
                };

                for (var part = 0; part < _buildParts.Count; part++)
                {
                    int from = _buildParts[part];
                    int to = part + 1 < _buildParts.Count ? _buildParts[part + 1] : _buildLetterCount;
                    ToRuns(from, to, out phrase.letters[part], out phrase.counts[part]);
                }

                var key = phrase.letters[0][0];
                if (!_phrases.TryGetValue(key, out var list))
                {
                    list = new List<ProfanityPhrase>();
                    _phrases.Add(key, list);
                }

                list.Add(phrase);
            }

            Count++;
            return true;
        }

        /// <summary>
        /// Marks a word or phrase as always fine, like "Scunthorpe" or "moby dick".
        /// </summary>
        public void Allow(string word)
        {
            Allow(word, null);
        }

        /// <summary>
        /// Marks a word or phrase as always fine, like "Scunthorpe" or "moby dick". Language specific.
        /// </summary>
        public void Allow(string word, string language)
        {
            if (word != null)
                Allow(word, 0, word.Length, language);
        }

        internal void Allow(string text, int start, int end, string language)
        {
            Trim(text, ref start, ref end);

            if (start >= end)
                return;

            // No letters noted, allow lists hold other languages' words too (faggyú in en)
            uint bit = LanguageBit(language);

            if (text.IndexOf('*', start, end - start) >= 0)
            {
                AllowPiece(text, start, end, bit);
                return;
            }

            _buildParts.Clear();
            int partStart = -1;

            for (var i = start; i <= end; i++)
            {
                bool inWord = i < end && char.IsLetterOrDigit(TextNormalizer.Fold(text[i]));

                if (inWord)
                {
                    if (partStart < 0)
                        partStart = i;
                    continue;
                }

                if (partStart < 0)
                    continue;

                _buildParts.Add(partStart);
                _buildParts.Add(i);
                partStart = -1;
            }

            int parts = _buildParts.Count / 2;

            if (parts == 0)
                return;

            if (parts == 1)
            {
                _allowed.Add(text, _buildParts[0], _buildParts[1], bit != 0 ? bit : AnyLanguage);
                return;
            }

            var words = new string[parts];

            for (var part = 0; part < parts; part++)
                words[part] = FoldToString(text, _buildParts[part * 2], _buildParts[part * 2 + 1]);

            var key = words[0][0];
            if (!_allowedPhrases.TryGetValue(key, out var list))
            {
                list = new List<string[]>();
                _allowedPhrases.Add(key, list);
            }

            list.Add(words);
            _allowedPhraseCount++;
        }

        // piece*, *piece or *piece*: a word with it in it is fine
        private void AllowPiece(string text, int start, int end, uint bit)
        {
            int bodyStart = start;
            int bodyEnd = end;

            while (bodyStart < bodyEnd && text[bodyStart] == '*')
                bodyStart++;

            while (bodyEnd > bodyStart && text[bodyEnd - 1] == '*')
                bodyEnd--;

            Trim(text, ref bodyStart, ref bodyEnd);

            if (bodyStart >= bodyEnd)
                return;

            for (var i = bodyStart; i < bodyEnd; i++)
            {
                if (!char.IsLetterOrDigit(TextNormalizer.Fold(text[i])))
                    return;
            }

            _allowedPieces.Add(new AllowedPiece
            {
                letters = FoldToString(text, bodyStart, bodyEnd),
                start = text[start] != '*',
                end = text[end - 1] != '*',
                languages = bit != 0 ? bit : AnyLanguage
            });
        }

        public void Clear()
        {
            _anchored.Clear();
            _floating.Clear();
            Array.Clear(_entries, 0, _entryCount);
            _entryCount = 0;
            _phrases.Clear();
            _allowed.Clear();
            _allowedPhrases.Clear();
            _allowedPhraseCount = 0;
            _allowedPieces.Clear();
            _common.Clear();
            _languages.Clear();
            _letters.Clear();
            Array.Clear(_silly, 0, _silly.Length);
            Array.Clear(_sillyArrays, 0, _sillyArrays.Length);
            Count = 0;
        }

        private void Insert(Trie trie, ProfanityEntry entry)
        {
            int node = Trie.Root;

            for (var i = 0; i < _buildLetterCount; i++)
                node = trie.GetOrAdd(node, _buildLetters[i]);

            ReserveEntries(_entryCount + 1);

            int index = _entryCount++;
            _entries[index] = entry;
            _entryNext[index] = Trie.None;

            // At the end of the chain, so entries keep the order they were listed in
            if (trie.firstEntry[node] == Trie.None)
            {
                trie.firstEntry[node] = index;
                return;
            }

            int last = trie.firstEntry[node];
            ProfanityEntry first = null;

            while (true)
            {
                var other = _entries[last];

                if (first == null && other.kind == entry.kind)
                    first = other;

                if (_entryNext[last] == Trie.None)
                    break;

                last = _entryNext[last];
            }

            _entryNext[last] = index;

            // Matching stops at the first of a kind, the other languages are reached from it
            if (first == null || entry.language == 0)
                return;

            while (true)
            {
                if (first.language == entry.language)
                    return;

                if (first.sibling == null)
                    break;

                first = first.sibling;
            }

            first.sibling = entry;
        }

        private void ToRuns(int from, int to, out char[] letters, out int[] counts)
        {
            int runs = 0;

            for (var i = from; i < to; i++)
            {
                if (i == from || _buildLetters[i] != _buildLetters[i - 1])
                    runs++;
            }

            letters = new char[runs];
            counts = new int[runs];
            int run = -1;

            for (var i = from; i < to; i++)
            {
                if (i == from || _buildLetters[i] != _buildLetters[i - 1])
                    letters[++run] = _buildLetters[i];

                counts[run]++;
            }
        }

        /// <summary>
        /// Adds an everyday word. Two words are only read as one when neither is common: "fu ck" but not "pen is".
        /// </summary>
        public void AddCommon(string word)
        {
            AddCommon(word, null);
        }

        /// <summary>
        /// Adds an everyday word. Two words are only read as one when neither is common: "fu ck" but not "pen is". Language specific.
        /// </summary>
        public void AddCommon(string word, string language)
        {
            if (word != null)
                AddCommon(word, 0, word.Length, language);
        }

        internal void AddCommon(string text, int start, int end, string language)
        {
            Trim(text, ref start, ref end);

            if (start >= end)
                return;

            uint bit = LanguageBit(language);
            NoteLetters(text, start, end, bit);
            _common.Add(text, start, end, bit != 0 ? bit : AnyLanguage);
        }

        internal bool IsCommon(string text, int start, int end)
        {
            return _common.Find(text, start, end) != 0;
        }

        // Languages the word is allowed in, 0 when it isn't
        internal uint AllowedLanguages(string text, int start, int end)
        {
            uint languages = _allowed.Find(text, start, end);

            for (var i = 0; i < _allowedPieces.Count; i++)
            {
                if (HasPiece(text, start, end, _allowedPieces[i]))
                    languages |= _allowedPieces[i].languages;
            }

            return languages;
        }

        private static bool HasPiece(string text, int start, int end, AllowedPiece piece)
        {
            int length = piece.letters.Length;

            if (length > end - start || (piece.start && piece.end && length != end - start))
                return false;

            int last = piece.start ? start : end - length;

            for (var at = piece.end ? end - length : start; at <= last; at++)
            {
                if (FoldedAt(text, at, piece.letters))
                    return true;
            }

            return false;
        }

        private static bool FoldedAt(string text, int at, string letters)
        {
            for (var i = 0; i < letters.Length; i++)
            {
                if (TextNormalizer.Fold(text[at + i]) != TextNormalizer.Fold(letters[i]))
                    return false;
            }

            return true;
        }

        // False when its the listed word with other accents: szár isn't szar, but szar and sz4r are
        internal bool SameAccents(string text, int start, int end, ProfanityEntry entry)
        {
            if (entry.language == 0)
                return true;

            var word = entry.word;
            int length = word.Length;

            if (length > end - start || (entry.kind == MatchKind.Exact && length != end - start))
                return true;

            bool found = false;
            int last = entry.anchoredStart ? start : end - length;

            for (var at = entry.anchoredEnd ? end - length : start; at <= last; at++)
            {
                if (!FoldedAt(text, at, word))
                    continue;

                found = true;

                if (AccentsAgree(text, at, word, entry.language))
                    return true;
            }

            return !found;
        }

        // Unaccented letters could be anything, an accented one the language uses has to be the listed one
        private bool AccentsAgree(string text, int at, string word, uint language)
        {
            for (var i = 0; i < word.Length; i++)
            {
                var character = text[at + i];

                if (character < 128 || !char.IsLetter(character))
                    continue;

                character = char.ToLowerInvariant(character);

                if (character != word[i] && _letters.TryGetValue(character, out var users) && (users & language) != 0)
                    return false;
            }

            return true;
        }

        // Languages where the word is ordinary
        internal uint WordLanguages(string text, int start, int end)
        {
            return _common.Find(text, start, end) | _allowed.Find(text, start, end);
        }

        // Languages that use every special letter in it, 0 when it has none of them
        internal uint LetterLanguages(string text, int start, int end)
        {
            uint languages = AnyLanguage;
            bool any = false;

            for (var i = start; i < end; i++)
            {
                var character = text[i];

                if (character < 128 || !char.IsLetter(character) || !_letters.TryGetValue(char.ToLowerInvariant(character), out var users))
                    continue;

                languages &= users;
                any = true;
            }

            return any ? languages : 0;
        }

        // 0 when no words were added for it, en-US reads as en
        internal uint FindLanguage(string code)
        {
            if (string.IsNullOrEmpty(code))
                return 0;

            for (var i = 0; i < _languages.Count; i++)
            {
                if (SameCode(_languages[i], code))
                    return 1u << i;
            }

            return 0;
        }

        private uint LanguageBit(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return 0;

            uint bit = FindLanguage(code);

            if (bit != 0 || _languages.Count >= MaxLanguages)
                return bit;

            // Stored without the region, en-US is en
            code = code.Trim();
            int cut = code.IndexOfAny(_regionSeparators);
            _languages.Add((cut > 0 ? code.Substring(0, cut) : code).ToLowerInvariant());
            return 1u << (_languages.Count - 1);
        }

        private static readonly char[] _regionSeparators = { '-', '_', ' ' };

        private static int BitIndex(uint bit)
        {
            int index = 0;

            while (bit > 1)
            {
                bit >>= 1;
                index++;
            }

            return index;
        }

        private static bool SameCode(string code, string other)
        {
            int start = 0;
            int end = other.Length;

            while (start < end && char.IsWhiteSpace(other[start]))
                start++;

            for (var i = start; i < end; i++)
            {
                if (other[i] == '-' || other[i] == '_' || char.IsWhiteSpace(other[i]))
                {
                    end = i;
                    break;
                }
            }

            if (end - start != code.Length)
                return false;

            for (var i = 0; i < code.Length; i++)
            {
                if (char.ToLowerInvariant(other[start + i]) != code[i])
                    return false;
            }

            return true;
        }

        private void NoteLetters(string text, int start, int end, uint bit)
        {
            if (bit == 0)
                return;

            for (var i = start; i < end; i++)
            {
                var character = text[i];

                if (character < 128 || !char.IsLetter(character))
                    continue;

                character = char.ToLowerInvariant(character);
                _letters.TryGetValue(character, out var users);
                _letters[character] = users | bit;
            }
        }

        internal static bool HasSpecialLetter(string text, int start, int end)
        {
            for (var i = start; i < end; i++)
            {
                if (text[i] >= 128 && char.IsLetter(text[i]))
                    return true;
            }

            return false;
        }

        private static void Trim(string text, ref int start, ref int end)
        {
            while (start < end && char.IsWhiteSpace(text[start]))
                start++;

            while (end > start && char.IsWhiteSpace(text[end - 1]))
                end--;
        }

        // The one string a listed word keeps, written straight from the list text
        private string Lowercase(string text, int start, int end)
        {
            int length = end - start;

            if (_chars.Length < length)
                _chars = new char[Math.Max(length, _chars.Length * 2)];

            for (var i = 0; i < length; i++)
                _chars[i] = char.ToLowerInvariant(text[start + i]);

            return new string(_chars, 0, length);
        }

        private string FoldToString(string text, int start, int end)
        {
            lock (_builder)
            {
                _builder.Clear();
                for (var i = start; i < end; i++)
                    _builder.Append(TextNormalizer.Fold(text[i]));
                return _builder.ToString();
            }
        }

        internal ProfanityEntry Match(Glyph[] glyphs, int count, bool tolerant, bool whole)
        {
            if (count == 0)
                return null;

            var search = new Search { trie = _anchored, glyphs = glyphs, count = count, tolerant = tolerant, budget = MaxSteps };
            var entry = Walk(new Step { node = Trie.Root }, ref search);

            if (entry != null || whole || _floating.IsEmpty)
                return entry;

            search.trie = _floating;

            for (var start = 0; start < count; start++)
            {
                search.budget = MaxSteps;
                entry = Walk(new Step { node = Trie.Root, position = start }, ref search);

                if (entry != null)
                    return entry;
            }

            return null;
        }

        private ProfanityEntry Walk(Step step, ref Search search)
        {
            if (--search.budget < 0)
                return null;

            var trie = search.trie;
            int node = step.node;
            ProfanityEntry here = null;

            if (!step.justSkipped && AcceptsSkips(step))
            {
                for (var e = trie.firstEntry[node]; e != Trie.None; e = _entryNext[e])
                {
                    if (!_entries[e].anchoredEnd || step.position == search.count)
                    {
                        here = _entries[e];
                        break;
                    }
                }

                // A longer entry for the rest of the word wins over a shorter wildcard: arschloch => ekel over arsch*
                if (here != null && (here.anchoredEnd || step.position == search.count || !trie.HasChildren(node)))
                    return here;
            }

            return Descend(step, ref search) ?? here;
        }

        private ProfanityEntry Descend(Step step, ref Search search)
        {
            var trie = search.trie;
            int node = step.node;

            bool hasChildren = trie.HasChildren(node);
            char nodeLetter = trie.letters[node];
            ProfanityEntry found;

            // Left out vowels, never the first letter or half of a double vowel (coolie isn't cole)
            if (hasChildren && search.tolerant && step.depth > 0)
            {
                for (var v = 0; v < Vowels.Length; v++)
                {
                    var vowel = Vowels[v];
                    int skipped;

                    if (vowel == nodeLetter || (skipped = trie.Child(node, vowel)) == Trie.None)
                        continue;

                    if (trie.Child(skipped, vowel) != Trie.None)
                        continue;

                    var skip = step;
                    skip.node = skipped;
                    skip.depth++;
                    skip.skipped++;
                    skip.justSkipped = true;

                    found = Walk(skip, ref search);
                    if (found != null)
                        return found;
                }
            }

            if (step.position == search.count)
                return null;

            var glyph = search.glyphs[step.position];

            if (hasChildren)
            {
                int next = trie.Child(node, glyph.letter);

                if (next != Trie.None)
                {
                    found = Walk(Advance(step, next, glyph.letter, glyph, search.count), ref search);
                    if (found != null)
                        return found;
                }

                var alternates = glyph.alternates;

                if (alternates != null)
                {
                    for (var i = 0; i < alternates.Length; i++)
                    {
                        if ((next = trie.Child(node, alternates[i])) == Trie.None)
                            continue;

                        found = Walk(Advance(step, next, alternates[i], glyph, search.count), ref search);
                        if (found != null)
                            return found;
                    }
                }
            }

            if (!search.tolerant || step.depth == 0)
                return null;

            // Stretched letters, also when a symbol does the stretching: fuuuck, fa4g, f@@g
            if (!step.justSkipped && step.position > 0 && Reads(glyph, nodeLetter) && Reads(search.glyphs[step.position - 1], nodeLetter))
            {
                var stay = step;
                stay.position++;
                found = Walk(stay, ref search);
                if (found != null)
                    return found;
            }

            // A symbol stuck in between letters: fu|ck, sh$it
            if (glyph.filler)
            {
                var past = step;
                past.position++;
                past.justSkipped = false;
                return Walk(past, ref search);
            }

            return null;
        }

        private static bool Reads(Glyph glyph, char letter)
        {
            if (glyph.letter == letter)
                return true;

            return glyph.alternates != null && !char.IsLetter(glyph.letter) && glyph.alternates.IndexOf(letter) >= 0;
        }

        // A typed vowel means a real word (batch, morn), except a last one (ngga)...
        private static bool AcceptsSkips(Step step)
        {
            return step.skipped == 0 || (!step.typedVowel && step.depth >= SkipMinWord && step.depth - step.skipped >= SkipMinTyped);
        }

        private static Step Advance(Step step, int node, char reading, Glyph glyph, int count)
        {
            // A digit standing in for a vowel is still evasion: b4strd
            if (step.position + 1 < count && char.IsLetter(glyph.letter) && Vowels.IndexOf(reading) >= 0)
                step.typedVowel = true;

            step.node = node;
            step.position++;
            step.depth++;
            step.justSkipped = false;
            return step;
        }

        // How many words from here are covered by an allowed phrase
        internal int MatchAllowedPhrase(string text, List<ProfanityFilter.Token> tokens, int tokenIndex)
        {
            var first = tokens[tokenIndex];

            // Only symbols (!!!), nothing to look up
            if (first.coreEnd <= first.coreStart || !_allowedPhrases.TryGetValue(TextNormalizer.Fold(text[first.coreStart]), out var list))
                return 0;

            int longest = 0;

            for (var phraseIndex = 0; phraseIndex < list.Count; phraseIndex++)
            {
                var parts = list[phraseIndex];

                if (parts.Length <= longest || tokenIndex + parts.Length > tokens.Count)
                    continue;

                bool matched = true;

                for (var part = 0; part < parts.Length && matched; part++)
                {
                    var token = tokens[tokenIndex + part];
                    var word = parts[part];

                    if (token.coreEnd - token.coreStart != word.Length)
                    {
                        matched = false;
                        break;
                    }

                    for (var charIndex = 0; charIndex < word.Length; charIndex++)
                    {
                        if (TextNormalizer.Fold(text[token.coreStart + charIndex]) != word[charIndex])
                        {
                            matched = false;
                            break;
                        }
                    }
                }

                if (matched)
                    longest = parts.Length;
            }

            return longest;
        }

        internal ProfanityEntry MatchPhrase(List<char> letters, List<int> counts, List<ProfanityFilter.Token> tokens, int tokenIndex, bool tolerant, out int lastToken)
        {
            lastToken = tokenIndex;

            var first = tokens[tokenIndex];
            if (first.runCount == 0 || !_phrases.TryGetValue(letters[first.runStart], out var list))
                return null;

            for (var part = 0; part < list.Count; part++)
            {
                var phrase = list[part];
                int parts = phrase.letters.Length;

                if (tokenIndex + parts > tokens.Count)
                    continue;

                bool matched = true;

                for (var part2 = 0; part2 < parts && matched; part2++)
                {
                    var token = tokens[tokenIndex + part2];
                    var partLetters = phrase.letters[part2];
                    var partCounts = phrase.counts[part2];

                    if (token.runCount != partLetters.Length)
                    {
                        matched = false;
                        break;
                    }

                    for (var k = 0; k < partLetters.Length; k++)
                    {
                        int actual = counts[token.runStart + k];

                        if (letters[token.runStart + k] != partLetters[k] ||
                            (tolerant ? actual < partCounts[k] : actual != partCounts[k]))
                        {
                            matched = false;
                            break;
                        }
                    }
                }

                if (!matched)
                    continue;

                lastToken = tokenIndex + parts - 1;
                return phrase.entry;
            }

            return null;
        }
    }
}