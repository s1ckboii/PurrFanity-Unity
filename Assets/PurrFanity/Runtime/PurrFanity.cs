using System;
using System.Collections.Generic;
using System.Text;

namespace PurrFanity
{
    // Old name, kept so 0.3.x code still compiles. Goes away in a later version.
    [Obsolete("PurrFanity is now Profanity.")]
    public static class PurrFanity
    {
        public const string ResourcesFolder = Profanity.ResourcesFolder;
        public const string DefaultProfileName = Profanity.DefaultProfileName;

        public static event Action<ProfanityBlockedCall> onCallBlocked
        {
            add => Profanity.onCallBlocked += value;
            remove => Profanity.onCallBlocked -= value;
        }

        public static ProfanityProfile defaultProfile
        {
            get => Profanity.defaultProfile;
            set => Profanity.defaultProfile = value;
        }

        public static void RegisterProfile(string name, ProfanityProfile profile) => Profanity.RegisterProfile(name, profile);

        public static bool UnregisterProfile(string name) => Profanity.UnregisterProfile(name);

        public static ProfanityProfile GetProfile(string name) => Profanity.GetProfile(name);

        public static string Filter(string text, ProfanityProfile profile = null, string language = null)
            => Profanity.Filter(text, profile, language);

        public static bool TryFilter(string text, out string filtered, ProfanityProfile profile = null, string language = null)
            => Profanity.TryFilter(text, out filtered, profile, language);

        public static bool Contains(string text, ProfanityProfile profile = null, string language = null)
            => Profanity.Contains(text, profile, language);

        public static bool Contains(string text, out ProfanityCategory categories, ProfanityProfile profile = null, string language = null)
            => Profanity.Contains(text, out categories, profile, language);

        public static bool TryFilterNonAlloc(string text, StringBuilder output, ProfanityProfile profile = null, string language = null)
            => Profanity.TryFilterNonAlloc(text, output, profile, language);

        public static ProfanityResult Check(string text, ProfanityProfile profile = null, string language = null)
            => Profanity.Check(text, profile, language);

        public static bool TryCheckNonAlloc(string text, StringBuilder output, List<ProfanityMatch> matches, ProfanityProfile profile = null, string language = null)
            => Profanity.TryCheckNonAlloc(text, output, matches, profile, language);
    }
}
