using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace PurrFanity
{
    /// <summary>
    /// What gets filtered and how.
    /// </summary>
    [CreateAssetMenu(menuName = "PurrNet/PurrFanity/Profile", fileName = "PurrFanity Profile", order = -200)]
    public class ProfanityProfile : ScriptableObject, ISerializationCallbackReceiver
    {
        [Serializable]
        public struct CategoryAction
        {
            public ProfanityCategory category;
            public ProfanityAction action;
        }

        [Serializable]
        public struct LanguageSillyWords
        {
            [Tooltip("Any uses them for every language.")]
            [Language("Any")]
            public string language;
            
            public string[] words;
        }

        private static readonly ProfanityCategory[] _builtInCategories =
        {
            ProfanityCategory.Mild, ProfanityCategory.Strong, ProfanityCategory.Sexual, ProfanityCategory.Insults,
            ProfanityCategory.Racism, ProfanityCategory.Phobic, ProfanityCategory.Ableism
        };

        private static readonly string[] _builtInFiles =
        {
            "mild", "strong", "sexual", "insults", "racism", "phobic", "ableism"
        };

        private const string AllowFile = "allow";
        private const string CommonFile = "common";
        private const string SillyFile = "silly";
        private const string RegionsFile = "regions";

        // A built-in list file read for a rebuild, dropped right after
        private struct ListFile
        {
            public TextAsset asset;
            public string text;
            public string language;

            // Index into _builtInCategories, or one of the two below
            public int kind;
        }

        private const int AllowKind = -1;
        private const int CommonKind = -2;
        private const int SillyKind = -3;

        // Reused by every rebuild, emptied after each
        private static readonly List<ListFile> _listFiles = new List<ListFile>(32);

        // Folders read for this rebuild, so en-US and en-GB load en once
        private static readonly HashSet<string> _loadedFolders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        [Tooltip("Off lets all text through unchanged, for things like a streamer mode toggle.")]
        [SerializeField] private bool _enabled = true;

        [Tooltip("Built-in languages to load. A region (en-GB) also loads the words its language shares. Anyone is welcome to contribute more word lists!")]
        [Language(regions: true)]
        [SerializeField] private string[] _languages = { "en-US", "en-GB", "en-AU", "hu", "de", "es-ES" };

        [Tooltip("Decides words fine in one loaded language but filtered in another (asz, ass) when the message doesn't tell. None filters them.")]
        [Language("None")]
        [SerializeField] private string _fallbackLanguage = "en";

        [Tooltip("Kinds of words that get filtered.")]
        [SerializeField] private ProfanityCategory _categories = ProfanityCategory.All;

        [Tooltip("What happens to a filtered word.")]
        [SerializeField] private ProfanityAction _action = ProfanityAction.Mask;

        [Tooltip("Categories with their own action, like blocking slurs.")]
        [SerializeField] private CategoryAction[] _categoryActions = Array.Empty<CategoryAction>();

        [Tooltip("How masked words look: ****, f*ck, f***, f**k or @#$%.")]
        [SerializeField] private MaskStyle _maskStyle = MaskStyle.All;
        [SerializeField] private char _maskCharacter = '*';

        [Tooltip("The characters the Symbols style cycles through.")]
        [SerializeField] private string _maskSymbols = ProfanityFilterSettings.defaultMaskSymbols;

        [Tooltip("Your own words for Replace Silly. A language left out uses its built-in silly.txt.")]
        [SerializeField] private LanguageSillyWords[] _customSillyWords = Array.Empty<LanguageSillyWords>();

        // Before 0.3.5 the silly words were one list here, moved into _customSillyWords on load
        [FormerlySerializedAs("_sillyWords")]
        [SerializeField, HideInInspector] private string[] _oldSillyWords;

        [Tooltip("Sees through tricks like sh1t, shiiit and s h i t.")]
        [SerializeField] private bool _detectEvasion = true;

        [Tooltip("Your own word lists.")]
        [SerializeField] private List<ProfanityWordList> _customLists = new List<ProfanityWordList>();

        [Tooltip("Words and phrases that are always fine, like homo sapiens.")]
        [SerializeField] private List<string> _allowedWords = new List<string>();

        [NonSerialized] private ProfanityFilter _filter;
        [NonSerialized] private int _builtVersion;

        /// <summary>
        /// Built on first use, and again after every change.
        /// </summary>
        public ProfanityFilter Filter
        {
            get
            {
                if (_filter == null || _builtVersion != ProfanityWordList.changeCount)
                    Rebuild();
                return _filter;
            }
        }

        public ProfanityCategory Categories
        {
            get => _categories;
            set
            {
                _categories = value;
                Invalidate();
            }
        }

        public ProfanityAction Action
        {
            get => _action;
            set
            {
                _action = value;
                Invalidate();
            }
        }

        /// <summary>
        /// Off lets all text through unchanged. Cheap to flip, nothing gets rebuilt.
        /// </summary>
        public bool Enabled
        {
            get => _enabled;
            set
            {
                _enabled = value;

                if (_filter != null)
                    _filter.settings.Enabled = value;
            }
        }

        public MaskStyle MaskStyle
        {
            get => _maskStyle;
            set
            {
                _maskStyle = value;
                Invalidate();
            }
        }

        public string MaskSymbols
        {
            get => _maskSymbols;
            set
            {
                _maskSymbols = value;
                Invalidate();
            }
        }

        public char MaskCharacter
        {
            get => _maskCharacter;
            set
            {
                _maskCharacter = value;
                Invalidate();
            }
        }

        public bool DetectEvasion
        {
            get => _detectEvasion;
            set
            {
                _detectEvasion = value;
                Invalidate();
            }
        }

        public string[] Languages
        {
            get => _languages;
            set
            {
                _languages = value;
                Invalidate();
            }
        }

        public string FallbackLanguage
        {
            get => _fallbackLanguage;
            set
            {
                _fallbackLanguage = value;

                if (_filter != null)
                    _filter.settings.FallbackLanguage = value;
            }
        }

        /// <summary>
        /// Your own silly words for every language, over the built-in silly.txt files. Empty uses the built-in ones.
        /// </summary>
        public string[] SillyWords
        {
            get => GetSillyWords(null) ?? Array.Empty<string>();
            set => SetSillyWords(null, value);
        }

        public IReadOnlyList<LanguageSillyWords> SillyWordSets => _customSillyWords;

        /// <summary>
        /// Your own silly words for one language, null when it uses its built-in ones. No language is every language.
        /// </summary>
        public string[] GetSillyWords(string language)
        {
            int index = FindSillyWords(language);
            return index >= 0 ? _customSillyWords[index].words : null;
        }

        /// <summary>
        /// Sets your own silly words for one language, or for every language with none. Empty goes back to the built-in ones.
        /// </summary>
        public void SetSillyWords(string language, params string[] words)
        {
            language = language?.Trim() ?? string.Empty;
            int index = FindSillyWords(language);
            _customSillyWords ??= Array.Empty<LanguageSillyWords>();

            if (words == null || words.Length == 0)
            {
                if (index >= 0)
                {
                    var list = new List<LanguageSillyWords>(_customSillyWords);
                    list.RemoveAt(index);
                    _customSillyWords = list.ToArray();
                }
            }
            else if (index >= 0)
                _customSillyWords[index].words = words;
            else
            {
                Array.Resize(ref _customSillyWords, _customSillyWords.Length + 1);
                _customSillyWords[_customSillyWords.Length - 1] = new LanguageSillyWords { language = language, words = words };
            }

            Invalidate();
        }

        private int FindSillyWords(string language)
        {
            language = language?.Trim() ?? string.Empty;

            if (_customSillyWords == null)
                return -1;

            for (var i = 0; i < _customSillyWords.Length; i++)
            {
                if (string.Equals(_customSillyWords[i].language?.Trim() ?? string.Empty, language, StringComparison.OrdinalIgnoreCase))
                    return i;
            }

            return -1;
        }

        public IReadOnlyList<ProfanityWordList> CustomLists => _customLists;
        public IReadOnlyList<string> AllowedWords => _allowedWords;

        /// <summary>
        /// Filters every built-in language and category with asterisks.
        /// </summary>
        public static ProfanityProfile CreateDefault()
        {
            var profile = CreateInstance<ProfanityProfile>();
            profile.name = "Default (built-in)";
            profile.hideFlags = HideFlags.DontSave;
            return profile;
        }

        public void SetCategoryAction(ProfanityCategory category, ProfanityAction categoryAction)
        {
            for (var i = 0; i < _categoryActions.Length; i++)
            {
                if (_categoryActions[i].category != category)
                    continue;

                _categoryActions[i].action = categoryAction;
                Invalidate();
                return;
            }

            Array.Resize(ref _categoryActions, _categoryActions.Length + 1);
            _categoryActions[_categoryActions.Length - 1] = new CategoryAction
            {
                category = category,
                action = categoryAction
            };
            Invalidate();
        }

        public void AddWordList(ProfanityWordList list)
        {
            if (!list || _customLists.Contains(list))
                return;

            _customLists.Add(list);
            Invalidate();
        }

        public bool RemoveWordList(ProfanityWordList list)
        {
            if (!_customLists.Remove(list))
                return false;

            Invalidate();
            return true;
        }

        public void AllowWord(string word)
        {
            if (string.IsNullOrWhiteSpace(word) || _allowedWords.Contains(word))
                return;

            _allowedWords.Add(word);
            Invalidate();
        }

        public void Invalidate()
        {
            _filter = null;
        }

        /// <summary>
        /// Loads the word lists and builds the filter now instead of on first use.
        /// </summary>
        public void Rebuild()
        {
            var dictionary = new ProfanityDictionary();
            _loadedFolders.Clear();

            if (_languages != null)
            {
                for (var l = 0; l < _languages.Length; l++)
                    FindLanguage(_languages[l]);
            }

            LoadLists(dictionary);

            for (var i = 0; i < _customLists.Count; i++)
            {
                var list = _customLists[i];

                if (list && (_categories & list.category) != 0)
                    list.AddTo(dictionary);
            }

            for (var i = 0; i < _allowedWords.Count; i++)
                dictionary.Allow(_allowedWords[i]);

            var settings = new ProfanityFilterSettings
            {
                Action = _action,
                Enabled = _enabled,
                MaskCharacter = _maskCharacter,
                MaskStyle = _maskStyle,
                MaskSymbols = string.IsNullOrEmpty(_maskSymbols) ? ProfanityFilterSettings.defaultMaskSymbols : _maskSymbols,
                DetectEvasion = _detectEvasion,
                FallbackLanguage = _fallbackLanguage
            };

            for (var i = 0; i < (_customSillyWords?.Length ?? 0); i++)
            {
                var set = _customSillyWords[i];

                if (set.words != null && set.words.Length > 0)
                    settings.SetSillyWords(set.language, set.words);
            }

            for (var i = 0; i < _categoryActions.Length; i++)
            {
                var entry = _categoryActions[i];

                for (var bit = 0; bit < 31; bit++)
                {
                    var single = (ProfanityCategory)(1 << bit);

                    if ((entry.category & single) != 0)
                        settings.SetCategoryAction(single, entry.action);
                }
            }

            _filter = new ProfanityFilter(dictionary, settings);
            _builtVersion = ProfanityWordList.changeCount;
        }

        // en-GB loads en and en-GB, plain en loads en and every region in its regions.txt
        private void FindLanguage(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return;

            code = code.Trim();
            int dash = code.IndexOf('-');
            var language = dash > 0 ? code.Substring(0, dash) : code;
            bool found = LoadFolder(language);

            if (dash > 0)
                found = LoadFolder(code);
            else
                LoadRegions(language);

            if (!found)
                Debug.LogWarning($"[PurrFanity] No word lists found for language '{code}' (looked in Resources/{PurrFanity.ResourcesFolder}/WordLists/{code}/).", this);
        }

        private void LoadRegions(string language)
        {
            var asset = Resources.Load<TextAsset>(Folder(language) + RegionsFile);

            if (!asset)
                return;

            var lines = asset.text.Split('\n');
            Release(asset);

            for (var i = 0; i < lines.Length; i++)
            {
                var region = lines[i].Trim();

                if (region.Length > 0 && region[0] != '#')
                    LoadFolder(region);
            }
        }

        // False when the folder has no lists
        private bool LoadFolder(string name)
        {
            if (!_loadedFolders.Add(name))
                return true;

            var folder = Folder(name);
            bool foundAny = false;

            for (var i = 0; i < _builtInCategories.Length; i++)
            {
                var asset = Resources.Load<TextAsset>(folder + _builtInFiles[i]);

                if (!asset)
                    continue;

                foundAny = true;

                if ((_categories & _builtInCategories[i]) != 0)
                    AddListFile(asset, name, i);
                else
                    Release(asset);
            }

            foundAny |= Load(folder + AllowFile, name, AllowKind);
            foundAny |= Load(folder + CommonFile, name, CommonKind);
            foundAny |= Load(folder + SillyFile, name, SillyKind);
            return foundAny;
        }

        private static bool Load(string path, string language, int kind)
        {
            var asset = Resources.Load<TextAsset>(path);

            if (asset)
                AddListFile(asset, language, kind);

            return asset;
        }

        private static string Folder(string name)
        {
            return $"{PurrFanity.ResourcesFolder}/WordLists/{name}/";
        }

        private static void AddListFile(TextAsset asset, string language, int kind)
        {
            // .text makes a new string on every read, so it's read once
            _listFiles.Add(new ListFile { asset = asset, text = asset.text, language = language, kind = kind });
        }

        // Every table sized once from the total, then the files are let go
        private static void LoadLists(ProfanityDictionary dictionary)
        {
            int words = 0;
            int common = 0;
            int allowed = 0;

            for (var i = 0; i < _listFiles.Count; i++)
            {
                var file = _listFiles[i];
                int length = file.text?.Length ?? 0;

                if (file.kind == CommonKind)
                    common += length;
                else if (file.kind == AllowKind)
                    allowed += length;
                else if (file.kind != SillyKind)
                    words += length;
            }

            dictionary.Reserve(words, common, allowed);

            for (var i = 0; i < _listFiles.Count; i++)
            {
                var file = _listFiles[i];

                if (file.kind == CommonKind)
                    WordListParser.ParseCommon(file.text, dictionary, file.language);
                else if (file.kind == AllowKind)
                    WordListParser.ParseAllowed(file.text, dictionary, file.language);
                else if (file.kind == SillyKind)
                    WordListParser.ParseSilly(file.text, dictionary, file.language);
                else
                    WordListParser.Parse(file.text, _builtInCategories[file.kind], dictionary, file.language);

                Release(file.asset);
            }

            _listFiles.Clear();
        }

        // The words live in the dictionary now, the text asset can go. Only in play mode, the editor may still be showing it.
        private static void Release(TextAsset asset)
        {
            if (Application.isPlaying)
                Resources.UnloadAsset(asset);
        }

        private void OnValidate()
        {
            Invalidate();
        }

        public void OnBeforeSerialize()
        {
        }

        // The old single list becomes the words for every language, unless its still the old default
        public void OnAfterDeserialize()
        {
            SplitEnglish();

            if (_oldSillyWords == null || _oldSillyWords.Length == 0)
                return;
            _customSillyWords ??= Array.Empty<LanguageSillyWords>();

            if (!SameWords(_oldSillyWords, ProfanityFilterSettings.defaultSillyWords) && FindSillyWords(null) < 0)
            {
                Array.Resize(ref _customSillyWords, _customSillyWords.Length + 1);
                _customSillyWords[_customSillyWords.Length - 1] = new LanguageSillyWords { language = string.Empty, words = _oldSillyWords };
            }

            _oldSillyWords = null;
        }

        // Before 0.3.5 English was one folder, en. Removing this later
        private static readonly string[] _englishRegions = { "en-US", "en-GB", "en-AU" };

        private void SplitEnglish()
        {
            if (_languages == null || Array.IndexOf(_languages, "en") < 0)
                return;

            var codes = new List<string>(_languages.Length + 2);

            foreach (var code in _languages)
            {
                var add = code == "en" ? _englishRegions : new[] { code };

                foreach (var c in add)
                {
                    if (!codes.Contains(c))
                        codes.Add(c);
                }
            }

            _languages = codes.ToArray();
        }

        private static bool SameWords(string[] a, string[] b)
        {
            if (a.Length != b.Length)
                return false;

            for (var i = 0; i < a.Length; i++)
            {
                if (a[i] != b[i])
                    return false;
            }

            return true;
        }
    }
}