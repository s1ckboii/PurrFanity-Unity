using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace PurrFanity.Editor
{
    [CustomEditor(typeof(ProfanityProfile))]
    public class ProfanityProfileEditor : UnityEditor.Editor
    {
        private const float SizeFieldWidth = 48f;
        private const float AddAllWidth = 60f;

        private static readonly GUIContent _addAll = new GUIContent("Add all", "Adds every language and region with word lists in the project.");

        private string _testText = string.Empty;
        private string _testLanguage = string.Empty;

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            var property = serializedObject.GetIterator();

            for (bool enter = true; property.NextVisible(enter); enter = false)
            {
                using (new EditorGUI.DisabledScope(property.propertyPath == "m_Script"))
                {
                    if (property.propertyPath == "_languages")
                        DrawLanguages(property);
                    else
                        EditorGUILayout.PropertyField(property, true);
                }
            }

            serializedObject.ApplyModifiedProperties();

            var profile = (ProfanityProfile)target;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Try it", EditorStyles.boldLabel);

            _testText = EditorGUILayout.TextField("Text", _testText);

            var languages = Languages(profile.Languages);

            if (languages.Count > 1)
                _testLanguage = PickLanguage(languages, _testLanguage);

            if (!profile.Enabled)
            {
                EditorGUILayout.HelpBox("Turned off, text passes through unchanged.", MessageType.None);
                return;
            }

            var result = profile.Filter.Check(_testText, null, _testLanguage);

            if (result.blocked)
                EditorGUILayout.HelpBox($"Blocked. Matched: {result.categories}", MessageType.Warning);
            else if (result.hasProfanity)
                EditorGUILayout.HelpBox($"{result.filtered}\n\nMatched: {result.categories}", MessageType.Info);
            else
                EditorGUILayout.HelpBox("Nothing to filter.", MessageType.None);

            EditorGUILayout.LabelField("Words loaded", profile.Filter.dictionary.Count.ToString());
        }

        private static void DrawLanguages(SerializedProperty list)
        {
            var rect = EditorGUILayout.GetControlRect(true, EditorGUI.GetPropertyHeight(list, true));
            var button = new Rect(rect.xMax - SizeFieldWidth - AddAllWidth - 4f, rect.y, AddAllWidth, EditorGUIUtility.singleLineHeight);
            var e = Event.current;

            if (e.type == EventType.MouseDown && e.button == 0 && button.Contains(e.mousePosition))
            {
                AddAllLanguages(list);
                e.Use();
            }

            EditorGUI.PropertyField(rect, list, true);

            if (e.type == EventType.Repaint)
                EditorStyles.miniButton.Draw(button, _addAll, button.Contains(e.mousePosition), false, false, false);
        }

        private static void AddAllLanguages(SerializedProperty list)
        {
            var all = LanguageDrawer.Shown(true);

            for (var i = 0; i < all.Count; i++)
            {
                if (Has(list, all[i]))
                    continue;

                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).stringValue = all[i];
            }
        }

        private static bool Has(SerializedProperty list, string code)
        {
            for (var i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).stringValue == code)
                    return true;
            }

            return false;
        }

        private static List<string> Languages(string[] codes)
        {
            var languages = new List<string>();

            if (codes == null)
                return languages;

            for (var i = 0; i < codes.Length; i++)
            {
                var code = codes[i]?.Trim();

                if (string.IsNullOrEmpty(code))
                    continue;

                int dash = code.IndexOf('-');

                if (dash > 0)
                    code = code.Substring(0, dash);

                if (!languages.Contains(code))
                    languages.Add(code);
            }

            return languages;
        }

        private static string PickLanguage(List<string> languages, string current)
        {
            var names = new string[languages.Count + 1];
            names[0] = "None (uses Fallback Language)";
            int selected = 0;

            for (var i = 0; i < languages.Count; i++)
            {
                names[i + 1] = LanguageDrawer.Name(languages[i]);

                if (languages[i] == current)
                    selected = i + 1;
            }

            int picked = EditorGUILayout.Popup("Sender Language", selected, names);
            return picked == 0 ? string.Empty : languages[picked - 1];
        }
    }
}