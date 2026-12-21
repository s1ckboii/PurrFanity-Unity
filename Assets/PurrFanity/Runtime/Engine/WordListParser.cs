using System;

namespace PurrFanity
{
    /// <summary>
    /// Reads the word list text format, one entry per line. Reads the text in place: the only strings made are the ones the dictionary keeps.
    /// </summary>
    public static class WordListParser
    {
        private enum Kind
        {
            Words,
            Common,
            Allowed,
            Silly
        }

        /// <summary>
        /// Returns how many entries were added.
        /// </summary>
        public static int Parse(string text, ProfanityCategory category, ProfanityDictionary dictionary)
        {
            return Parse(text, category, dictionary, null);
        }

        /// <summary>
        /// Returns how many entries were added based on the specified language.
        /// </summary>
        public static int Parse(string text, ProfanityCategory category, ProfanityDictionary dictionary, string language)
        {
            return Read(text, Kind.Words, category, dictionary, language);
        }

        public static int ParseCommon(string text, ProfanityDictionary dictionary, string language = null)
        {
            return Read(text, Kind.Common, ProfanityCategory.None, dictionary, language);
        }

        public static int ParseAllowed(string text, ProfanityDictionary dictionary, string language = null)
        {
            return Read(text, Kind.Allowed, ProfanityCategory.None, dictionary, language);
        }

        /// <summary>
        /// Reads a silly.txt, one word or short phrase per line, for Replace Silly.
        /// </summary>
        public static int ParseSilly(string text, ProfanityDictionary dictionary, string language)
        {
            return Read(text, Kind.Silly, ProfanityCategory.None, dictionary, language);
        }

        private static int Read(string text, Kind kind, ProfanityCategory category, ProfanityDictionary dictionary, string language)
        {
            if (dictionary == null)
                throw new ArgumentNullException(nameof(dictionary));

            if (string.IsNullOrEmpty(text))
                return 0;

            int added = 0;
            int position = 0;

            while (position < text.Length)
            {
                int start = position;
                int end = text.IndexOfAny(_newLines, position);

                if (end < 0)
                    end = text.Length;

                position = end + 1;
                Trim(text, ref start, ref end);

                if (start >= end || text[start] == '#')
                    continue;

                switch (kind)
                {
                    case Kind.Common:
                        dictionary.AddCommon(text, start, end, language);
                        added++;
                        break;

                    case Kind.Allowed:
                        dictionary.Allow(text, start, end, language);
                        added++;
                        break;

                    case Kind.Silly:
                        dictionary.AddSilly(text, start, end, language);
                        added++;
                        break;

                    default:
                        string[] replacements = null;
                        int arrow = text.IndexOf("=>", start, end - start, StringComparison.Ordinal);

                        if (arrow >= 0)
                        {
                            replacements = ReadReplacements(text, arrow + 2, end);
                            end = arrow;
                        }

                        if (dictionary.Add(text, start, end, category, language, replacements))
                            added++;
                        break;
                }
            }

            return added;
        }

        // "a, b ,c" into a string each, nothing else made
        private static string[] ReadReplacements(string text, int start, int end)
        {
            int count = 0;

            for (int from = start; from <= end;)
            {
                int to = NextComma(text, from, end);
                int a = from;
                int b = to;
                Trim(text, ref a, ref b);

                if (b > a)
                    count++;

                from = to + 1;
            }

            if (count == 0)
                return null;

            var replacements = new string[count];
            int index = 0;

            for (int from = start; from <= end;)
            {
                int to = NextComma(text, from, end);
                int a = from;
                int b = to;
                Trim(text, ref a, ref b);

                if (b > a)
                    replacements[index++] = text.Substring(a, b - a);

                from = to + 1;
            }

            return replacements;
        }

        private static int NextComma(string text, int from, int end)
        {
            int comma = from < end ? text.IndexOf(',', from, end - from) : -1;
            return comma < 0 ? end : comma;
        }

        private static void Trim(string text, ref int start, ref int end)
        {
            while (start < end && char.IsWhiteSpace(text[start]))
                start++;

            while (end > start && char.IsWhiteSpace(text[end - 1]))
                end--;
        }

        private static readonly char[] _newLines = { '\n', '\r' };
    }
}