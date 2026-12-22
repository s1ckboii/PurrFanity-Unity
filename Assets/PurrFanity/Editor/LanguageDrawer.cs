using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace PurrFanity.Editor
{
    [CustomPropertyDrawer(typeof(LanguageAttribute))]
    internal sealed class LanguageDrawer : PropertyDrawer
    {
        private const string ListsFolder = "/Resources/PurrFanity/WordLists/";

        private static List<string> _codes;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.String)
            {
                EditorGUI.PropertyField(position, property, label);
                return;
            }

            var language = (LanguageAttribute)attribute;
            var none = language.None;
            var codes = Shown(language.Regions);

            if (none != null)
                codes.Insert(0, string.Empty);

            // A code without word lists in this project still shows, so it isnt lost
            var current = property.stringValue ?? string.Empty;

            if (!codes.Contains(current))
                codes.Add(current);

            var names = new GUIContent[codes.Count];

            for (var i = 0; i < codes.Count; i++)
                names[i] = new GUIContent(codes[i].Length == 0 ? none ?? "None" : Label(codes[i], language.Regions));

            EditorGUI.BeginProperty(position, label, property);
            int picked = EditorGUI.Popup(position, label, codes.IndexOf(current), names);

            if (picked >= 0 && codes[picked] != current)
                property.stringValue = codes[picked];

            EditorGUI.EndProperty();
        }

        private static List<string> Codes()
        {
            if (_codes != null)
                return _codes;

            _codes = FindCodes();
            EditorApplication.projectChanged -= Forget;
            EditorApplication.projectChanged += Forget;
            return _codes;
        }

        // Every folder of word lists, built-in and your own
        private static List<string> FindCodes()
        {
            var codes = new SortedSet<string>();
            var guids = AssetDatabase.FindAssets("t:TextAsset");

            for (var i = 0; i < guids.Length; i++)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[i]);
                int at = path.IndexOf(ListsFolder, StringComparison.Ordinal);

                if (at < 0)
                    continue;

                int start = at + ListsFolder.Length;
                int slash = path.IndexOf('/', start);

                if (slash > start)
                    codes.Add(path.Substring(start, slash - start));
            }

            return new List<string>(codes);
        }

        // Regions with the languages that have none (en-GB, de), or only languages (en, de)
        internal static List<string> Shown(bool regions)
        {
            var all = Codes();
            var shown = new List<string>(all.Count);

            for (var i = 0; i < all.Count; i++)
            {
                var code = all[i];

                if (regions ? HasRegions(code, all) : code.IndexOf('-') > 0)
                    continue;

                shown.Add(code);
            }

            // A region whose language has no folder of its own still gives its language
            if (!regions)
            {
                for (var i = 0; i < all.Count; i++)
                {
                    int dash = all[i].IndexOf('-');

                    if (dash > 0 && !shown.Contains(all[i].Substring(0, dash)))
                        shown.Add(all[i].Substring(0, dash));
                }
            }

            return shown;
        }

        private static bool HasRegions(string code, List<string> all)
        {
            if (code.IndexOf('-') >= 0)
                return false;

            for (var i = 0; i < all.Count; i++)
            {
                if (all[i].Length > code.Length && all[i][code.Length] == '-' && all[i].StartsWith(code, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        // A language with regions picked as a whole loads all of them
        private static string Label(string code, bool regions)
        {
            var name = Name(code);
            return regions && HasRegions(code, Codes()) ? name.Replace($"({code})", $"(all regions, {code})") : name;
        }

        private static void Forget()
        {
            _codes = null;
        }

        // English (en)
        internal static string Name(string code)
        {
            if (string.IsNullOrEmpty(code))
                return "(empty)";

            try
            {
                var culture = CultureInfo.GetCultureInfo(code);

                if (!string.IsNullOrEmpty(culture.EnglishName) && culture.EnglishName != code)
                    return $"{culture.EnglishName} ({code})";
            }
            catch (CultureNotFoundException)
            {
                
            }

            return code;
        }
    }
}