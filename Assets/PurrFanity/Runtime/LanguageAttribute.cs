using UnityEngine;

namespace PurrFanity
{
    // Picks a language from the word lists in the project instead of typing its code
    public sealed class LanguageAttribute : PropertyAttribute
    {
        // Label of the empty choice, null when there's none
        public string None { get; }

        // Lists regions (en-GB, en-US) in place of the language they share
        public bool Regions { get; }

        public LanguageAttribute(string none = null, bool regions = false)
        {
            None = none;
            Regions = regions;
        }
    }
}