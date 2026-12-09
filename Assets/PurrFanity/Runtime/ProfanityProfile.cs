using System;
using System.Collections.Generic;
using UnityEngine;

namespace PurrFanity
{
    /// <summary>
    /// What gets filtered and how.
    /// </summary>
    [CreateAssetMenu(menuName = "PurrNet/PurrFanity/Profile", fileName = "PurrFanity Profile", order = -200)]
    public class ProfanityProfile : ScriptableObject
    {
        [Serializable]
        public struct CategoryAction
        {
            public ProfanityCategory category;
            public ProfanityAction action;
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

        // Reused by every rebuild, emptied after each
        private static readonly List<ListFile> _listFiles = new List<ListFile>(32);

        [Tooltip("Off lets all text through unchanged, for things like a streamer mode toggle.")]
        [SerializeField] private bool _enabled = true;

        [Tooltip("Built-in languages to load. Anyone is welcome to contribute more word lists!")]
        [Language]
        [SerializeField] private string[] _languages = { "en", "hu", "de" };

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

        [Tooltip("The words Replace Silly picks from.")]
        [SerializeField] private string[] _sillyWords = (string[])ProfanityFilterSettings.defaultSillyWords.Clone();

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

        public string[] SillyWords
        {
            get => _sillyWords;
            set
            {
                _sillyWords = value;
                Invalidate();
            }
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
                SillyWords = _sillyWords,
                FallbackLanguage = _fallbackLanguage
            };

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

        private void FindLanguage(string language)
        {
            if (string.IsNullOrWhiteSpace(language))
                return;

            language = language.Trim();
            var folder = $"{PurrFanity.ResourcesFolder}/WordLists/{language}/";
            bool foundAny = false;

            for (var i = 0; i < _builtInCategories.Length; i++)
            {
                var asset = Resources.Load<TextAsset>(folder + _builtInFiles[i]);

                if (!asset)
                    continue;

                foundAny = true;

                if ((_categories & _builtInCategories[i]) != 0)
                    AddListFile(asset, language, i);
                else
                    Release(asset);
            }

            var allow = Resources.Load<TextAsset>(folder + AllowFile);

            if (allow)
                AddListFile(allow, language, AllowKind);

            var common = Resources.Load<TextAsset>(folder + CommonFile);

            if (common)
                AddListFile(common, language, CommonKind);

            if (!foundAny)
            {
                Debug.LogWarning($"[PurrFanity] No word lists found for language '{language}' (looked in Resources/{folder}).", this);
            }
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
                else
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
    }
}