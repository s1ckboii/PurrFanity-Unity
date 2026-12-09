using System.Globalization;

namespace PurrFanity
{
    // Word lists and messages go through the same folding, so they always meet in the same form
    internal static class TextNormalizer
    {
        // U+00C0..U+00FF, '.' means no base letter
        private const string Latin1 =
            "aaaaaaaceeeeiiiidnooooo.ouuuuy.s" +
            "aaaaaaaceeeeiiiidnooooo.ouuuuy.y";

        // U+0100..U+017F
        private const string LatinExtendedA =
            "aaaaaaccccccccddddeeeeeeeeeegggggggghhhhiiiiiiiiiiiijjkkkllllllllll" +
            "nnnnnnnnnoooooooorrrrrrssssssssttttttuuuuuuuuuuuuwwyyyzzzzzzs";

        // Several characters drawn as one letter: f|_|ck, |\|, c()ck. Longest first.
        private static readonly string[] _sequences =
        {
            "\\/\\/", "/\\/\\", "|\\/|", "|\\|", "|_|", "|-|", "/\\", "\\/", "|<", "|)", "|3", "()"
        };

        private const string SequenceLetters = "wmmnuhavkdbo";

        public static bool IsLeetSymbol(char character)
        {
            return character switch
            {
                '@' or '$' or '!' or '|' or '+' or '€' or '¢' or '£' or '¡' or '§' or '©' or '®' or '¥' or '(' or '<' or '[' or '{' => true,
                _ => false,
            };
        }

        // Zero width characters and combining marks, skipped inside a word
        public static bool IsInvisible(char c)
        {
            if (c < '̀')
                return false;

            var category = char.GetUnicodeCategory(c);
            return category == UnicodeCategory.NonSpacingMark || category == UnicodeCategory.EnclosingMark || category == UnicodeCategory.Format;
        }

        public static bool IsWordChar(char c, bool detectEvasion)
        {
            return IsLetter(c) || char.IsDigit(c) || (detectEvasion && IsLeetSymbol(c)) || IsInvisible(c);
        }

        // Letters, and symbols drawn as one (ⓕ)
        public static bool IsLetter(char c)
        {
            return char.IsLetter(c) || (c >= 'Ⓐ' && c <= 'ⓩ') || (c >= '⒜' && c <= '⒵');
        }

        // How many characters from index read as one: a sequence, one word character, or 0 when it isn't part of a word
        public static int WordCharLength(string text, int index, bool detectEvasion)
        {
            if (detectEvasion && Sequence(text, index, out _) is var length && length > 0)
                return length;

            return IsWordChar(text[index], detectEvasion) ? 1 : 0;
        }

        // Length of a look-alike sequence at index, 0 when there's none
        public static int Sequence(string text, int index, out char letter)
        {
            letter = '\0';
            var first = text[index];

            if (first != '|' && first != '/' && first != '\\' && first != '(')
                return 0;

            for (var s = 0; s < _sequences.Length; s++)
            {
                var sequence = _sequences[s];

                if (index + sequence.Length > text.Length)
                    continue;

                bool same = true;

                for (var i = 0; i < sequence.Length && same; i++)
                    same = text[index + i] == sequence[i];

                if (!same)
                    continue;

                letter = SequenceLetters[s];
                return sequence.Length;
            }

            return 0;
        }

        // Lowercase, no accents, look-alikes from other scripts mapped to latin
        public static char Fold(char character)
        {
            if (character < 128)
            {
                if (character >= 'A' && character <= 'Z')
                    return (char)(character + 32);
                return character;
            }

            if (character >= 'À' && character <= 'ÿ')
            {
                var mapped = Latin1[character - 'À'];
                return mapped == '.' ? char.ToLowerInvariant(character) : mapped;
            }

            if (character >= 'Ā' && character <= 'ſ')
            {
                var mapped = LatinExtendedA[character - 'Ā'];
                return mapped == '.' ? char.ToLowerInvariant(character) : mapped;
            }

            if (character >= 'Ａ' && character <= 'Ｚ')
                return (char)(character - 'Ａ' + 'a');
            if (character >= 'ａ' && character <= 'ｚ')
                return (char)(character - 'ａ' + 'a');
            if (character >= '０' && character <= '９')
                return (char)(character - '０' + '0');

            // Circled and bracketed letters: ⓕⓤⓒⓚ, Ⓕ, ⒡
            if (character >= 'Ⓐ' && character <= 'Ⓩ')
                return (char)(character - 'Ⓐ' + 'a');
            if (character >= 'ⓐ' && character <= 'ⓩ')
                return (char)(character - 'ⓐ' + 'a');
            if (character >= '⒜' && character <= '⒵')
                return (char)(character - '⒜' + 'a');

            return Unconfuse(char.ToLowerInvariant(character));
        }

        private static char Unconfuse(char character)
        {
            return character switch
            {
                // Cyrillic
                'а' => 'a',
                'в' => 'b',
                'е' or 'ё' => 'e',
                'к' => 'k',
                'м' => 'm',
                'н' => 'h',
                'о' => 'o',
                'п' => 'n',
                'р' => 'p',
                'с' => 'c',
                'т' => 't',
                'у' => 'y',
                'х' => 'x',
                'ь' => 'b',
                'і' or 'ї' => 'i',
                'ј' => 'j',
                'ѕ' => 's',
                'һ' => 'h',
                'ԁ' => 'd',
                'ӏ' => 'l',
                'ԛ' => 'q',
                'ѵ' => 'v',
                'ш' => 'w',
                // Greek
                'α' => 'a',
                'β' => 'b',
                'γ' => 'y',
                'ε' => 'e',
                'η' => 'n',
                'ι' => 'i',
                'κ' => 'k',
                'μ' => 'u',
                'ν' => 'v',
                'ο' or 'σ' or 'θ' => 'o',
                'ρ' => 'p',
                'ς' => 's',
                'τ' => 't',
                'υ' => 'u',
                'χ' => 'x',
                'ω' => 'w',
                // Latin look-alikes: ƒuck, µ
                'ƒ' => 'f',
                'µ' => 'u',
                'ƀ' or 'ɓ' => 'b',
                'ƈ' => 'c',
                'ɗ' => 'd',
                'ǝ' or 'ɛ' => 'e',
                'ɠ' or 'ɡ' => 'g',
                'ɦ' => 'h',
                'ɨ' or 'ɩ' => 'i',
                'ʝ' => 'j',
                'ƙ' => 'k',
                'ɭ' => 'l',
                'ɱ' => 'm',
                'ɲ' => 'n',
                'ɵ' => 'o',
                'ƥ' => 'p',
                'ʂ' => 's',
                'ƭ' => 't',
                'ʉ' => 'u',
                'ʋ' => 'v',
                'ƴ' => 'y',
                'ʐ' => 'z',
                // Small caps: ꜰᴜᴄᴋ
                'ᴀ' => 'a',
                'ʙ' => 'b',
                'ᴄ' => 'c',
                'ᴅ' => 'd',
                'ᴇ' => 'e',
                'ꜰ' => 'f',
                'ɢ' => 'g',
                'ʜ' => 'h',
                'ɪ' => 'i',
                'ᴊ' => 'j',
                'ᴋ' => 'k',
                'ʟ' => 'l',
                'ᴍ' => 'm',
                'ɴ' => 'n',
                'ᴏ' => 'o',
                'ᴘ' => 'p',
                'ʀ' => 'r',
                'ꜱ' => 's',
                'ᴛ' => 't',
                'ᴜ' => 'u',
                'ᴠ' => 'v',
                'ᴡ' => 'w',
                'ʏ' => 'y',
                'ᴢ' => 'z',
                _ => character,
            };
        }

        // One reading per character, for phrases
        public static char Leet(char character)
        {
            if (char.IsLetter(character))
                return character;

            var readings = Alternates(character);
            return readings != null ? readings[0] : character;
        }

        // What else a character could be, null when nothing
        public static string Alternates(string text, int index)
        {
            var character = text[index];

            // In caps an I is just an I (MIST, BLIND)
            if (character == 'I')
                return NextToLowercase(text, index) ? "l" : null;

            return Alternates(character);
        }

        private static string Alternates(char character)
        {
            return character switch
            {
                '0' => "o",
                '1' => "il",
                '2' => "z",
                '3' => "e",
                '4' => "a",
                '5' => "s",
                '6' => "gb",
                '7' => "t",
                '8' => "b",
                '9' => "g",
                '@' => "a",
                '$' => "s",
                '!' => "il",
                '|' => "il",
                '+' => "t",
                '€' => "e",
                '¢' => "c",
                '£' => "l",
                '¡' => "i",
                '§' => "s",
                '©' => "c",
                '®' => "r",
                '¥' => "y",
                '(' or '<' or '[' or '{' => "c",
                'l' => "i",
                'v' or 'V' => "u",
                'q' or 'Q' => "g",
                'z' or 'Z' => "s",
                'k' or 'K' => "c",
                _ => null,
            };
        }

        private static bool NextToLowercase(string text, int index)
        {
            for (var i = index - 1; i <= index + 1; i += 2)
            {
                if (i >= 0 && i < text.Length && char.IsLower(text[i]))
                    return true;
            }

            return false;
        }
    }
}