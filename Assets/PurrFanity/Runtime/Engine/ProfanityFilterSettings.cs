using System.Collections.Generic;

namespace PurrFanity
{
    public sealed class ProfanityFilterSettings
    {
        public static readonly string[] defaultSillyWords =
        {
            "meow", "purr", "pebbles", "hiss", "nya", "floof", "whiskers", "paws", "maomao"
        };

        private readonly Dictionary<ProfanityCategory, ProfanityAction> _categoryActions = new Dictionary<ProfanityCategory, ProfanityAction>();

        /// <summary>
        /// Used for categories without an action of their own.
        /// </summary>
        public ProfanityAction Action { get; set; } = ProfanityAction.Mask;

        /// <summary>
        /// Off lets all text through unchanged, for things like a streamer mode toggle.
        /// </summary>
        public bool Enabled { get; set; } = true;
        public char MaskCharacter { get; set; } = '*';
        public MaskStyle MaskStyle { get; set; } = MaskStyle.All;

        /// <summary>
        /// The characters Symbols mask style cycles through.
        /// </summary>
        public string MaskSymbols { get; set; } = defaultMaskSymbols;
        public const string defaultMaskSymbols = "@#$%&!";

        /// <summary>
        /// Silly words for every language, over the built-in silly.txt files. Null uses the built-in ones.
        /// </summary>
        public string[] SillyWords { get; set; }

        private readonly Dictionary<string, string[]> _sillyByLanguage = new Dictionary<string, string[]>();

        /// <summary>
        /// Sees through tricks like sh1t, shiiit and s h i t.
        /// </summary>
        public bool DetectEvasion { get; set; } = true;

        /// <summary>
        /// Decides words fine in one loaded language but filtered in another, when nothing else does. Empty filters them.
        /// </summary>
        public string FallbackLanguage { get; set; }

        /// <summary>
        /// Silly words for one language, over its built-in silly.txt. Null or empty language sets <see cref="SillyWords"/>.
        /// </summary>
        public void SetSillyWords(string language, string[] words)
        {
            var code = Code(language);

            if (code == null)
                SillyWords = words;
            else if (words == null || words.Length == 0)
                _sillyByLanguage.Remove(code);
            else
                _sillyByLanguage[code] = words;
        }

        /// <summary>
        /// Silly words set for one language, null when it has none of its own.
        /// </summary>
        public string[] GetSillyWords(string language)
        {
            var code = Code(language);

            if (code == null)
                return SillyWords;

            return _sillyByLanguage.TryGetValue(code, out var words) ? words : null;
        }

        // Code already normalized by the dictionary, so nothing is allocated while filtering
        internal string[] SillyWordsOf(string code)
        {
            return code != null && _sillyByLanguage.Count > 0 && _sillyByLanguage.TryGetValue(code, out var words) ? words : null;
        }

        public void ClearSillyWords()
        {
            SillyWords = null;
            _sillyByLanguage.Clear();
        }

        // en-US is en
        private static string Code(string language)
        {
            if (string.IsNullOrWhiteSpace(language))
                return null;

            language = language.Trim();
            int cut = language.IndexOfAny(_regionSeparators);
            return (cut > 0 ? language.Substring(0, cut) : language).ToLowerInvariant();
        }

        private static readonly char[] _regionSeparators = { '-', '_', ' ' };

        public void SetCategoryAction(ProfanityCategory category, ProfanityAction categoryAction)
        {
            _categoryActions[category] = categoryAction;
        }

        public void ClearCategoryActions()
        {
            _categoryActions.Clear();
        }

        public ProfanityAction GetAction(ProfanityCategory category)
        {
            return _categoryActions.TryGetValue(category, out var categoryAction) ? categoryAction : Action;
        }
    }
}