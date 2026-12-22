using System;
using System.Collections.Generic;
using System.ComponentModel;
using UnityEngine.Scripting;

namespace PurrFanity
{
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static class PurrFilteredRuntime
    {
        // Reused for onCallBlocked, so a blocked call allocates nothing
        [ThreadStatic] private static List<ProfanityMatch> _matches;

        // False-skips the method body
        [Preserve]
        public static bool FilterArgument(ref string text, ProfanityActionOverride action, string profile, object target, string method)
        {
            if (string.IsNullOrEmpty(text))
                return true;

            var filter = PurrFanity.GetProfile(profile).Filter;
            ProfanityAction? forced = action == ProfanityActionOverride.Profile ? (ProfanityAction?)null : (ProfanityAction)action;

            var result = filter.CheckInto(text, _matches ??= new List<ProfanityMatch>(8), forced);

            if (!result.blocked)
            {
                text = result.filtered;
                return true;
            }

            PurrFanity.RaiseCallBlocked(new ProfanityBlockedCall(target, method, result));
            return false;
        }
    }
}