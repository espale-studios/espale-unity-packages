using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Espale.Localization.Backend
{
    /// <summary>
    /// A problem found by the <see cref="TranslationChecker"/>.
    /// </summary>
    internal readonly struct TranslationIssue
    {
        /// <summary>Key with the problem, null if the problem is about the whole file.</summary>
        public readonly string key;
        public readonly string message;

        public TranslationIssue(string key, string message)
        {
            this.key = key;
            this.message = message;
        }
    }

    /// <summary>
    /// Finds mistakes in the language files by comparing them with a reference language. Never changes any file.
    /// </summary>
    internal static class TranslationChecker
    {
        // How far a shifted value is searched for, and how many values in a row have to fit better there to call it a shift.
        private const int MAX_SHIFT = 5;
        private const int MIN_SHIFTED_VALUES = 3;

        private const int MAX_CHARACTERS_TO_LIST = 40;
        private const string LINE_BREAK_TAG = "<line_break>";

        private static readonly Regex tagRegex = new(@"</?[a-zA-Z#][^<>]*>");
        private static readonly Regex placeholderRegex = new(@"\{([^{},:]+)[^{}]*\}");
        private static readonly Regex numberRegex = new(@"\d+");

        /// <summary>
        /// Finds empty and repeated keys. Only the first one of a repeated key is ever used.
        /// </summary>
        public static List<TranslationIssue> CheckKeys(IReadOnlyList<string> keys)
        {
            var issues = new List<TranslationIssue>();
            var firstLines = new Dictionary<string, int>();

            for (var i = 0; i < keys.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(keys[i]))
                    issues.Add(new TranslationIssue(null, $"Line {i + 1} is empty."));
                else if (!firstLines.TryAdd(keys[i], i + 1))
                    issues.Add(new TranslationIssue(keys[i], $"Line {i + 1} repeats the key on line {firstLines[keys[i]]}."));
            }

            return issues;
        }

        /// <summary>
        /// Finds shifted lines, and tags and placeholders that don't match the reference language. Skips empty values.
        /// </summary>
        /// <param name="keys">all keys</param>
        /// <param name="reference">values of the reference language</param>
        /// <param name="values">values of the language to check</param>
        public static List<TranslationIssue> CheckValues(IReadOnlyList<string> keys, IReadOnlyList<string> reference, IReadOnlyList<string> values)
        {
            var issues = new List<TranslationIssue>();

            if (values.Count != keys.Count)
                issues.Add(new TranslationIssue(null, $"Has {values.Count} lines for {keys.Count} keys, so a line is missing or extra."));

            var count = Mathf.Min(keys.Count, Mathf.Min(reference.Count, values.Count));

            // Every value after a shift is on the wrong key, so comparing them would only hide the real problem.
            if (TryFindShift(reference, values, out var shiftStart, out var shift))
            {
                var direction = shift > 0 ? "down" : "up";
                issues.Add(new TranslationIssue(keys[shiftStart], $"Values look shifted {direction} by {Mathf.Abs(shift)}. The mistake is at this key or above it."));
                count = Mathf.Min(count, shiftStart);
            }

            for (var i = 0; i < count; i++)
            {
                if (string.IsNullOrWhiteSpace(reference[i]) || string.IsNullOrWhiteSpace(values[i])) continue;

                var referenceTokens = GetTags(reference[i]).Concat(GetPlaceholders(reference[i])).ToList();
                var tokens = GetTags(values[i]).Concat(GetPlaceholders(values[i])).ToList();

                var missing = Subtract(referenceTokens, tokens);
                var extra = Subtract(tokens, referenceTokens);

                if (missing.Count > 0) issues.Add(new TranslationIssue(keys[i], $"Missing {string.Join(" ", missing)}"));
                if (extra.Count > 0) issues.Add(new TranslationIssue(keys[i], $"Extra {string.Join(" ", extra)}"));

                if (missing.Count == 0 && extra.Count == 0 && CanBeFormatted(reference[i]) && !CanBeFormatted(values[i]))
                    issues.Add(new TranslationIssue(keys[i], "Has a broken { or }."));
            }

            return issues;
        }

        /// <summary>
        /// Finds the characters that the font can't display. Doesn't add anything to dynamic fonts.
        /// </summary>
        /// <param name="keys">all keys</param>
        /// <param name="values">values of the language to check</param>
        /// <param name="font">font to search, together with its fallbacks</param>
        /// <param name="includeGlobalFallbacks">also search the fallback and default fonts in the TextMeshPro settings</param>
        public static List<TranslationIssue> CheckFont(IReadOnlyList<string> keys, IReadOnlyList<string> values, TMP_FontAsset font, bool includeGlobalFallbacks)
        {
            var fonts = GetFontWithFallbacks(font, includeGlobalFallbacks);

            // Remember the first key of each character, so it can be opened from the window.
            var firstKeys = new SortedDictionary<int, string>();
            for (var i = 0; i < Mathf.Min(keys.Count, values.Count); i++)
            {
                foreach (var character in GetVisibleCharacters(values[i]))
                    firstKeys.TryAdd(character, keys[i]);
            }

            var missing = firstKeys.Keys.ToHashSet();
            foreach (var fontToSearch in fonts)
            {
                if (missing.Count == 0) break;
                RemoveSupportedCharacters(missing, fontToSearch);
            }

            var issues = new List<TranslationIssue>();
            if (missing.Count == 0) return issues;

            var sorted = missing.OrderBy(c => c).ToList();
            var list = string.Join(" ", sorted.Take(MAX_CHARACTERS_TO_LIST).Select(CharacterToText));
            if (sorted.Count > MAX_CHARACTERS_TO_LIST) list += " ...";

            issues.Add(new TranslationIssue(firstKeys[sorted[0]], $"{font.name} has no {list} ({sorted.Count} in total)"));
            return issues;
        }

        /// <summary>
        /// Searches for values that fit the reference language better a few lines above or below than on their own line.
        /// </summary>
        /// <param name="start">index of the first key with a shifted value</param>
        /// <param name="shift">how many lines the values moved, positive if they moved down</param>
        private static bool TryFindShift(IReadOnlyList<string> reference, IReadOnlyList<string> values, out int start, out int shift)
        {
            start = int.MaxValue;
            shift = 0;

            var referenceSignatures = reference.Select(GetSignature).ToArray();
            var signatures = values.Select(GetSignature).ToArray();

            for (var distance = 1; distance <= MAX_SHIFT; distance++)
            {
                foreach (var offset in new[] { distance, -distance })
                {
                    var runStart = -1;
                    var runLength = 0;

                    for (var i = 0; i < referenceSignatures.Length; i++)
                    {
                        // Values without any tag, placeholder or number say nothing about their place.
                        if (referenceSignatures[i] == "") continue;

                        var fitsInPlace = i < signatures.Length && signatures[i] == referenceSignatures[i];
                        var shiftedIndex = i + offset;
                        var fitsShifted = shiftedIndex >= 0 && shiftedIndex < signatures.Length && signatures[shiftedIndex] == referenceSignatures[i];

                        if (fitsInPlace || !fitsShifted)
                        {
                            runLength = 0;
                            continue;
                        }

                        if (runLength == 0) runStart = i;
                        runLength++;

                        if (runLength < MIN_SHIFTED_VALUES) continue;
                        if (runStart < start)
                        {
                            start = runStart;
                            shift = offset;
                        }
                        break;
                    }
                }
            }

            return shift != 0;
        }

        /// <summary>
        /// Returns the parts of a value that stay the same in every language.
        /// </summary>
        private static string GetSignature(string value)
        {
            var numbers = numberRegex.Matches(tagRegex.Replace(value, "")).Select(m => m.Value);
            return string.Join(" ", GetTags(value).Concat(GetPlaceholders(value)).Concat(numbers).OrderBy(t => t, StringComparer.Ordinal));
        }

        // Translations can break lines at different places, so line breaks don't count as tags.
        private static IEnumerable<string> GetTags(string value)
            => tagRegex.Matches(value).Select(m => m.Value).Where(t => t != LINE_BREAK_TAG);

        // A translation can use a placeholder more than once or format it differently, so only the name matters.
        private static IEnumerable<string> GetPlaceholders(string value)
            => placeholderRegex.Matches(value).Select(m => $"{{{m.Groups[1].Value.Trim()}}}").Distinct();

        private static List<string> Subtract(IEnumerable<string> tokens, IEnumerable<string> tokensToRemove)
        {
            var result = tokens.ToList();
            foreach (var token in tokensToRemove) result.Remove(token);
            return result;
        }

        private static bool CanBeFormatted(string value)
        {
            var indexes = placeholderRegex.Matches(value)
                .Select(m => int.TryParse(m.Groups[1].Value, out var index) ? index : -1)
                .ToList();
            if (indexes.Count == 0 || indexes.Any(i => i < 0 || i > 99)) return false;

            try
            {
                _ = string.Format(value, new object[indexes.Max() + 1]);
                return true;
            }
            catch (FormatException)
            {
                return false;
            }
        }

        private static IEnumerable<int> GetVisibleCharacters(string value)
        {
            var text = tagRegex.Replace(value, "");
            for (var i = 0; i < text.Length; i++)
            {
                int character = text[i];
                if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                    character = char.ConvertToUtf32(text[i], text[++i]);

                // TextMeshPro displays the no-break space with the normal space.
                if (character != 0xA0) yield return character;
            }
        }

        private static List<TMP_FontAsset> GetFontWithFallbacks(TMP_FontAsset font, bool includeGlobalFallbacks)
        {
            var fonts = new List<TMP_FontAsset>();
            AddFont(font);

            if (includeGlobalFallbacks && TMP_Settings.instance)
            {
                TMP_Settings.fallbackFontAssets?.ForEach(AddFont);
                AddFont(TMP_Settings.defaultFontAsset);
            }

            return fonts;

            void AddFont(TMP_FontAsset fontToAdd)
            {
                // Fonts can be fallbacks of each other.
                if (!fontToAdd || fonts.Contains(fontToAdd)) return;

                fonts.Add(fontToAdd);
                fontToAdd.fallbackFontAssetTable?.ForEach(AddFont);
            }
        }

        private static void RemoveSupportedCharacters(HashSet<int> characters, TMP_FontAsset font)
        {
            var table = font.characterLookupTable;
            if (table != null) characters.RemoveWhere(c => table.ContainsKey((uint) c));

            // Dynamic fonts add characters when they are needed. Ask the font file, because trying to add them changes the asset.
            if (font.atlasPopulationMode == AtlasPopulationMode.Static || !font.sourceFontFile) return;
            if (FontEngine.LoadFontFace(font.sourceFontFile) != FontEngineError.Success) return;

            characters.RemoveWhere(c => FontEngine.TryGetGlyphIndex((uint) c, out var glyphIndex) && glyphIndex != 0);
        }

        private static string CharacterToText(int character)
        {
            var text = char.IsSurrogate((char) character) && character <= char.MaxValue ? "" : char.ConvertFromUtf32(character);
            return text == "" || char.IsWhiteSpace(text, 0) || char.IsControl(text, 0) ? $"U+{character:X4}" : text;
        }
    }
}
