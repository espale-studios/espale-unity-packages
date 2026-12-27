using System.Collections.Generic;
using System.Linq;
using Espale.Utilities;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Espale.Localization.Backend
{
    /// <summary>
    /// Window that lists the mistakes in the language files, such as shifted lines, lost tags and characters missing from fonts.
    /// </summary>
    public class TranslationCheck : EditorWindow
    {
        [MenuItem("Espale Studios/Localization/Translation Check")]
        private static void OpenWindow() => GetWindow<TranslationCheck>("Translation Check").Show();

        private const int KEY_BUTTON_WIDTH = 200;
        private const int MAX_ISSUES_TO_DISPLAY = 200;

        [SerializeField] private Language referenceLanguage = Language.English;
        [SerializeField] private List<TMP_FontAsset> fonts = new();
        [SerializeField] private bool includeGlobalFallbacks = true;

        private SerializedObject serializedWindow;
        private Vector2 scrollPos;

        // Title of each group with its issues, null until the first check.
        private List<(string title, List<TranslationIssue> issues)> results;

        private void OnEnable()
        {
            minSize = new Vector2(400f, 250f);
            serializedWindow = new SerializedObject(this);
        }

        private void OnGUI()
        {
            DrawSettings();

            if (GUILayout.Button("Check", GUILayout.Height(30f))) Check();
            EditorScriptingUtilities.HorizontalLine(3);

            if (results == null) return;
            if (results.Count == 0)
            {
                EditorGUILayout.HelpBox("No issues found.", MessageType.Info);
                return;
            }

            scrollPos = EditorGUILayout.BeginScrollView(scrollPos);
            foreach (var (title, issues) in results) DrawIssues(title, issues);
            EditorGUILayout.EndScrollView();
        }

        private void DrawSettings()
        {
            var languages = Localizator.GetAvailableLanguages();
            var index = Mathf.Max(0, System.Array.IndexOf(languages, referenceLanguage));

            serializedWindow.Update();

            index = EditorGUILayout.Popup("Reference Language", index, languages.Select(l => l.ToString()).ToArray());
            if (index < languages.Length) serializedWindow.FindProperty(nameof(referenceLanguage)).intValue = (int) languages[index];

            EditorGUILayout.PropertyField(serializedWindow.FindProperty(nameof(fonts)));
            EditorGUILayout.PropertyField(
                serializedWindow.FindProperty(nameof(includeGlobalFallbacks)),
                new GUIContent("Use Global Fallbacks", "Also search the fallback and default fonts in the TextMeshPro settings.")
            );

            serializedWindow.ApplyModifiedProperties();
        }

        private void Check()
        {
            Localizator.RefreshAll(true);

            var keys = Localizator.Keys;
            var allValues = Localizator.LocalizedValues;
            results = new List<(string, List<TranslationIssue>)>();

            AddResult("Keys", TranslationChecker.CheckKeys(keys));

            foreach (var (language, values) in allValues)
            {
                var issues = new List<TranslationIssue>();

                // The reference language has nothing to compare with, but it can still have missing lines.
                if (allValues.TryGetValue(referenceLanguage, out var reference))
                    issues.AddRange(TranslationChecker.CheckValues(keys, reference, values));

                foreach (var font in fonts.Where(f => f).Distinct())
                    issues.AddRange(TranslationChecker.CheckFont(keys, values, font, includeGlobalFallbacks));

                AddResult(language.ToString(), issues);
            }

            void AddResult(string title, List<TranslationIssue> issues)
            {
                if (issues.Count > 0) results.Add((title, issues));
            }
        }

        private static void DrawIssues(string title, List<TranslationIssue> issues)
        {
            EditorGUILayout.LabelField($"{title} ({issues.Count})", EditorStyles.boldLabel);

            foreach (var issue in issues.Take(MAX_ISSUES_TO_DISPLAY))
            {
                EditorGUILayout.BeginHorizontal();

                if (issue.key == null) GUILayout.Space(KEY_BUTTON_WIDTH + 6f);
                else if (GUILayout.Button(issue.key, EditorStyles.miniButton, GUILayout.Width(KEY_BUTTON_WIDTH)))
                    KeyEditor.OpenKey(issue.key);

                // Rich text is off, so the tags in the message are visible.
                GUILayout.Label(issue.message, EditorStyles.wordWrappedLabel);

                EditorGUILayout.EndHorizontal();
            }

            if (issues.Count > MAX_ISSUES_TO_DISPLAY)
                EditorGUILayout.LabelField($"{issues.Count - MAX_ISSUES_TO_DISPLAY} more");

            EditorGUILayout.Space();
        }
    }
}
