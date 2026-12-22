using System;
using System.Collections.Generic;

namespace PurrFanity
{
    /// <summary>
    /// One filtered word or phrase in a checked text.
    /// </summary>
    public readonly struct ProfanityMatch
    {
        /// <summary>
        /// Where the match starts in the original text.
        /// </summary>
        public readonly int index;
        public readonly int length;

        /// <summary>
        /// The word list entry that matched, not what the player typed.
        /// </summary>
        public string word => entry.word;
        public ProfanityCategory category => entry.category;

        /// <summary>
        /// Language of the list it's from, like en. Null for lists without one.
        /// </summary>
        public string language => entry.languageCode;

        internal readonly int token;
        internal readonly ProfanityEntry entry;

        internal string[] replacements => entry.replacements;
        internal uint languageBit => entry.language;
        internal bool special => entry.special;

        internal ProfanityMatch(int index, int length, ProfanityEntry entry, int token = -1)
        {
            this.index = index;
            this.length = length;
            this.token = token;
            this.entry = entry;
        }
    }

    public readonly struct ProfanityResult
    {
        private static readonly ProfanityMatch[] _noMatches = Array.Empty<ProfanityMatch>();

        private readonly IReadOnlyList<ProfanityMatch> _matches;

        public readonly string original;
        public readonly string filtered;
        public readonly bool blocked;
        public readonly ProfanityCategory categories;
        public IReadOnlyList<ProfanityMatch> matches => _matches ?? _noMatches;
        public bool hasProfanity => _matches != null && _matches.Count > 0;

        internal ProfanityResult(string original, string filtered, bool blocked, ProfanityCategory categories, IReadOnlyList<ProfanityMatch> matches)
        {
            this.original = original;
            this.filtered = filtered;
            this.blocked = blocked;
            this.categories = categories;
            _matches = matches;
        }

        internal static ProfanityResult Clean(string text)
        {
            return new ProfanityResult(text, text, false, ProfanityCategory.None, null);
        }
    }
}