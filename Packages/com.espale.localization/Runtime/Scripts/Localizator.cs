using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using System.IO;
using System;

namespace Espale.Localization
{
    public static class Localizator
    {
        private static List<string> keys;
        private static Dictionary<Language, List<string>> localizedValues;

        private static Language currentLanguage = Language.English;

        private const string LNG_FILES_PATH = "Assets/Localization/";
        private const string DEFAULT_LNG_FILES_PATH = "Packages/com.espale.localization/Default Localization Dir/";
        private const string DEFAULT_LNG_FILES_LOC_PATH = "Localizations/";
        private const string DEFAULT_LNG_FILES_HELPERS_PATH = "Helpers/";
        private const string KEYS_FILE_NAME = "_keys.txt";
        private const string AVAILABLE_LANGUAGES_NAME = "_languages.txt";
        
        private const string LINE_BREAK_TEXT = "<line_break>";
        public const string LNG_NAME_KEY = "lng_name";
        public const string LOCALIZATION_ERROR_KEY = "lng_error";

        /// <summary>
        /// The <c>PlayerPrefs</c> key that <see cref="SaveCurrentLanguage"/> and <see cref="LoadSavedOrSystemLanguage"/> use.
        /// Set it before calling either, for example to keep the language that an older version of your game saved. The value
        /// is the language's ISO code, such as <c>en</c>.
        /// </summary>
        public static string SavedLanguageKey { get; set; } = "espale.localization.language";

        /// <summary>
        /// An array which consists of all the keys.
        /// </summary>
        public static List<string> Keys
        {
            get
            {
                if (keys == null) ReadLocalizationFile();
                return keys;
            }
            private set
            {
                keys = value;
            }
        }

        /// <summary>
        /// Returns a dictionary of languages where each value is an array of all the localized values
        /// </summary>
        /// <returns>a dictionary of languages where each value is an array of all the localized values</returns>
        internal static Dictionary<Language, List<string>> LocalizedValues
        {
            get
            {
                if (localizedValues == null) ReadLocalizationFile();
                return localizedValues; 
            }
            private set
            {
                localizedValues = value;
            }
        }

        /// <summary>
        /// Returns <c>LNG_FILES_PATH</c>, but creates the directory if it doesn't already exist.
        /// </summary>
        /// <returns>path to the language files</returns>
        /// <exception cref="DirectoryNotFoundException">Throws an error if the localization directory template could not be found.</exception>
        private static string GetLanguageFilesPath()
        {
            // Check if the resources folder, containing the localized values already exists, if so, return it.
            if (Directory.Exists(LNG_FILES_PATH + "Resources")) return LNG_FILES_PATH + "Resources";
            
            // Read the default directory containing the localization and the key files, make sure it exists
            var defaultDir = Directory.CreateDirectory(DEFAULT_LNG_FILES_PATH + DEFAULT_LNG_FILES_LOC_PATH);
            if (!defaultDir.Exists) throw new DirectoryNotFoundException("Default Localization Files Directory was not found.");
            
            // Create the resources folder
            var files = defaultDir.GetFiles();
            var resourcesPath = Path.Combine(LNG_FILES_PATH, "Resources/");
            Directory.CreateDirectory(resourcesPath);
            
            // Copy each localization file to the newly created resources folder
            foreach (var file in files)
                file.CopyTo(Path.Combine(resourcesPath, file.Name), false);

            // Read the Python helper functions from the defaults dir, make sure they exist
            defaultDir = Directory.CreateDirectory(DEFAULT_LNG_FILES_PATH + DEFAULT_LNG_FILES_HELPERS_PATH);
            if (!defaultDir.Exists) throw new DirectoryNotFoundException("Default Localization Helpers Directory was not found.");
            
            // Copy the helpers to the localization dir but not to the resources, they don't need shipment.
            files = defaultDir.GetFiles();
            foreach (var file in files) file.CopyTo(Path.Combine(LNG_FILES_PATH, file.Name), false);
            
            // Recall this function, the files should exist now.
            return GetLanguageFilesPath();
        }

        /// <summary>
        /// Returns the localized value for the given key. If a value is not found, uses the fallback language. If that has
        /// no match, returns language error in the current language
        /// </summary>
        /// <param name="key">The localized key</param>
        /// <param name="fallBackLanguage">Language to use if the current language has no localization for the given key</param>
        /// <param name="returnErrorString">If set to <c>true</c>, this will return "localization error" in the current language, else it will return an empty <c>string</c></param>
        /// <returns></returns>
        public static string GetString(string key, Language fallBackLanguage=Language.English, bool returnErrorString = true)
        {
            var result = GetStringWithCurrentLanguage(key, returnErrorString: false);
            if (!string.IsNullOrWhiteSpace(result)) return result.Trim();

            result = GetStringWithLanguage(key, fallBackLanguage, returnErrorString: false);
            if (!string.IsNullOrWhiteSpace(result)) return result.Trim();

            return returnErrorString ? GetStringWithCurrentLanguage(LOCALIZATION_ERROR_KEY, false) : "";
        }
        
        /// <summary>
        /// Returns the localized value for the given key with its <c>{0}</c>, <c>{1}</c>... placeholders replaced by the given
        /// arguments. Falls back to English and then to the localization error, like <see cref="GetString"/>.
        /// </summary>
        /// <remarks>
        /// Numbers and dates are written the way the current language writes them. If the value has a broken placeholder, it is
        /// returned without replacing anything instead of throwing an error.
        /// </remarks>
        /// <param name="key">The localized key</param>
        /// <param name="args">Values to put in the placeholders</param>
        /// <returns>the localized value with the arguments in place</returns>
        public static string GetFormattedString(string key, params object[] args) => Format(GetString(key), args);

        /// <summary>
        /// Returns the localized value for the given key, or the given text if the key doesn't exist or has no value in the
        /// current language and the fallback language.
        /// </summary>
        /// <param name="key">The localized key</param>
        /// <param name="defaultText">Text to return when there is no value</param>
        /// <param name="fallBackLanguage">Language to use if the current language has no localization for the given key</param>
        /// <returns>the localized value, or <paramref name="defaultText"/></returns>
        public static string GetStringOrDefault(string key, string defaultText, Language fallBackLanguage=Language.English)
        {
            var result = GetString(key, fallBackLanguage, returnErrorString: false);
            return string.IsNullOrEmpty(result) ? defaultText : result;
        }

        /// <summary>
        /// Puts the arguments in the placeholders of the text, using the culture of the current language.
        /// </summary>
        /// <returns>the formatted text, or the text as it is if there are no arguments or a placeholder is broken</returns>
        internal static string Format(string text, object[] args)
        {
            if (args == null || args.Length == 0) return text;

            try
            {
                return string.Format(LanguageTools.CultureFromLanguage(currentLanguage), text, args);
            }
            catch (FormatException)
            {
                return text;
            }
        }

        /// <summary>
        ///  Returns the localized value of the given key in the current language without any fallback language.
        /// </summary>
        /// <param name="key">The localized key</param>
        /// <param name="returnErrorString">If set to <c>true</c>, this will return "localization error" in the current language, else it will return an empty <c>string</c></param>
        /// <returns></returns>
        public static string GetStringWithCurrentLanguage(string key, bool returnErrorString = true)
            => GetStringWithLanguage(key, currentLanguage, returnErrorString: returnErrorString);

        /// <summary>
        ///  Returns the localized value of the given key in the specified language.
        /// </summary>
        /// <param name="key">The localized key</param>
        /// <param name="language">Language to localize the given key</param>
        /// <param name="returnErrorString">If set to <c>true</c>, this will return "localization error" in the current language, else it will return an empty <c>string</c></param>
        /// <returns></returns>
        public static string GetStringWithLanguage(string key, Language language, bool returnErrorString = true)
        {
            if (!LocalizedValues.ContainsKey(language))
                return "";

            var languageArray = LocalizedValues[language];
            var index = GetIndexOfKey(key);

            var doesLngFileContainsKey = languageArray.Count > index && index >= 0;

            if (!doesLngFileContainsKey || index == -1)
                return returnErrorString ? SavedLocalizedValToDisplayLocalizedVal(languageArray[GetIndexOfKey(LOCALIZATION_ERROR_KEY)]) : "";

            return SavedLocalizedValToDisplayLocalizedVal(languageArray[index]);
        }

        /// <summary>
        /// Returns a list of booleans that corresponds to the localization status of the key in the available languages.
        /// </summary>
        public static bool[] GetLocalizationStatusOfKey(string key)
        {
            var keyIndex = GetIndexOfKey(key);

            return LocalizedValues.Keys
                // A language file with missing lines can be shorter than the keys file.
                .Select(language => !string.IsNullOrWhiteSpace(LocalizedValues[language].ElementAtOrDefault(keyIndex)))
                .ToArray();
        }

        /// <summary>
        /// Returns the localized value in the raw format which it's saved in.
        /// </summary>
        /// <param name="key">key to return</param>
        /// <param name="language">language</param>
        /// <returns></returns>
        public static string GetStringRaw(string key, Language language=Language.English)
            => DisplayLocalizedValToSavedLocalizedVal(GetString(key, language, returnErrorString: false));

        /// <summary>
        /// Converts a given text into saveable key format.
        /// </summary>
        /// <param name="raw">raw text</param>
        /// <returns>raw text, in the key format.</returns>
        public static string ConvertRawToKey(string raw)
            => raw.Replace(' ', '_').Replace('\n', new char()).Replace(Environment.NewLine, "").ToLower();
        
        /// <summary>
        /// Replaces the line break special symbol with actual new lines.
        /// </summary>
        /// <param name="savedString">saved text</param>
        /// <returns>saved text with replaced special new line symbol</returns>
        private static string SavedLocalizedValToDisplayLocalizedVal(string savedString)
            => savedString.Trim().Replace(LINE_BREAK_TEXT, "\n");
        
        /// <summary>
        /// Replaces new lines with the special new line symbol.
        /// </summary>
        /// <param name="usableString">original text</param>
        /// <returns>original text with replaced new lines.</returns>
        private static string DisplayLocalizedValToSavedLocalizedVal(string usableString)
            => usableString.Replace(Environment.NewLine, LINE_BREAK_TEXT).Replace("\n", LINE_BREAK_TEXT).Trim();

        /// <summary>
        /// Tries adding the given key, returns true if successful
        /// </summary>
        /// <param name="key">Key to add</param>
        /// <returns>true if addition was successful, else false</returns>
        public static bool AddKey(string key)
        {
            key = ConvertRawToKey(key);
            if (DoesContainKey(key)) return false;

            Keys.Add(key);
            foreach (var lng in GetAvailableLanguages())
                LocalizedValues[lng].Add("");

            SaveLocalizationFile();
            
            return true;
        }

        /// <summary>
        /// Tries removing the given key, returns true if successful.
        /// </summary>
        /// <param name="key">key to remove</param>
        /// <returns>true if deletion was successful.</returns>
        public static bool RemoveKey(string key)
        {
            key = ConvertRawToKey(key);

            // Check for special keys
            if (key == LNG_NAME_KEY || key == LOCALIZATION_ERROR_KEY)
            {
                Debug.LogWarning($"You can not remove the \"{key}\" key");
                return false;
            }
            if (!DoesContainKey(key)) return false;
            var index = GetIndexOfKey(key);
            
            // Remove the key
            Keys.RemoveAt(index);
            
            // Remove the values
            foreach (var lng in GetAvailableLanguages())
                LocalizedValues[lng].RemoveAt(index);
            
            SaveLocalizationFile();
            return true;
        }

        /// <summary>
        /// Tries to rename the given key, returns true if successful.
        /// </summary>
        /// <param name="key">name of the key to rename</param>
        /// <param name="newName">new desired name of the current key, gets converted to the key format</param>
        /// <returns>true, if rename was successful, else false</returns>
        public static bool RenameKey(string key, string newName)
        {
            newName = ConvertRawToKey(newName);

            // Check for special keys
            if (key == LNG_NAME_KEY || key == LOCALIZATION_ERROR_KEY)
            {
                Debug.LogWarning($"You can not rename the \"{key}\" key");
                return false;
            }
            if (string.IsNullOrWhiteSpace(newName))
            {
                Debug.LogError("Tried to rename a key to an empty name");
                return false;
            }

            // Check if the rename is valid.
            var oldKeyRowIndex = GetIndexOfKey(key);
            var newKeyRowIndex = GetIndexOfKey(newName);
            if (oldKeyRowIndex == -1)
            {
                Debug.LogError("Tried to rename a key that doesn't exist");
                return false;
            }
            if (newKeyRowIndex != -1)
            {
                Debug.LogError("Tried to change the name of a key to an in-use key");
                return false;
            }

            Keys[oldKeyRowIndex] = newName;
            SaveLocalizationFile();
            return true;
        }

        /// <summary>
        /// Adds multiple localized values for a single key. uses <c>Localizator.AddLocalizedValue</c>
        /// </summary>
        /// <param name="key">key which to add the localized value into</param>
        /// <param name="localizedValues">array of localized values to add</param>
        /// <param name="languages">array of languages to add the localized values into, indexes must match with <c>localizedValues</c></param>
        public static void AddLocalizedValues(string key, string[] localizedValues, Language[] languages)
        {
            if (localizedValues.Length != languages.Length)
            {
                Debug.LogError($"Error mass adding localized values to the key: {key}, provided array of localized values and languages must have the same size.");
                return;
            }
            for (var i = 0; i < localizedValues.Length; i++)
                AddLocalizedValue(key, localizedValues[i], languages[i], saveToFile:false);
            
            SaveLocalizationFile();
        }
        
        /// <summary>
        /// Adds the given localized value to the database
        /// </summary>
        /// <param name="key">key which to add the localized value into</param>
        /// <param name="localizedValue">localized value to add</param>
        /// <param name="language">language to add the localized value into</param>
        /// <param name="saveToFile">if true, will save to the file. Only use false if you are mass editing and call <c>Localizator.SaveLocalizationFile</c> afterwards</param>
        public static void AddLocalizedValue(string key, string localizedValue, Language language, bool saveToFile=true)
        {
            var languageValues = LocalizedValues[language];

            // If the key doesn't exists, create it. `AddKey` converts the name to the key format, so search for the converted name.
            if (!DoesContainKey(key))
            {
                key = ConvertRawToKey(key);
                AddKey(key);
            }

            // If the user is trying to re-add the same value, return
            if (GetStringWithLanguage(key, language, false) == localizedValue) return;
            
            // Update the value
            languageValues[GetIndexOfKey(key)] = DisplayLocalizedValToSavedLocalizedVal(localizedValue);

            if (saveToFile) SaveLocalizationFile();
        }

        /// <summary>
        /// Reads each line of the given file, trims it, removes the last line if it's empty, and returns it.
        /// </summary>
        /// <param name="fileName">name of the file to read</param>
        /// <returns>IEnumerable of strings, containing each line</returns>
        private static IEnumerable<string> ReadAllLines(string fileName)
        {
#if UNITY_EDITOR
            var lines = File.ReadAllText(fileName);
#else
            // Resources.Load takes in file name without extension so use .Name here.
            var lines = Resources.Load<TextAsset>(fileName.Replace(".txt", "")).text;
#endif 
            var linesArray = lines.Split('\n');
            return linesArray
                .Select(l => l.Trim())
                // removes the last line if it's empty
                .Where((l, i) => i != linesArray.Length - 1 || !string.IsNullOrWhiteSpace(l)); 
        }

        /// <summary>
        /// Reads the localization files and assigns the appropriate fields.
        /// </summary>
        private static void ReadLocalizationFile()
        {
#if UNITY_EDITOR
            UnityEditor.AssetDatabase.Refresh();
#endif

            // Check all the languages available
            var fileNames = new List<string>();
#if UNITY_EDITOR
            // When checking the available languages, we can use File operations if we are running the code on build.
            // So we need to cache the languages available to a file in the Resources folder. we use `AVAILABLE_LANGUAGES_NAME` file for it.
            var dirInfo = new DirectoryInfo(GetLanguageFilesPath());
            var files = dirInfo.GetFiles("*.txt");
            fileNames = files.Select(f => f.FullName).ToList();

            // Save the file names without the path.
            File.WriteAllLines(
                Path.Combine(GetLanguageFilesPath(), AVAILABLE_LANGUAGES_NAME),
                files.Select(f => f.Name).Where(f => f != KEYS_FILE_NAME && f != AVAILABLE_LANGUAGES_NAME)
            );
#else
            fileNames = ReadAllLines(AVAILABLE_LANGUAGES_NAME).ToList();

            // AVAILABLE_LANGUAGES_NAME file does not contain the keys file's name so add it manually.
            fileNames.Add(KEYS_FILE_NAME);
#endif

            // Read each file
            localizedValues = new Dictionary<Language, List<string>>();
            foreach (var fileName in fileNames.Where(fileName => !fileName.Contains(AVAILABLE_LANGUAGES_NAME)))
            {
                if (fileName.Contains(KEYS_FILE_NAME))
                    keys = ReadAllLines(fileName).ToList();
                else
                {
                    // Get rid of the path for the ISO code search, if there is a path (there won't be a path before on builds.)
                    var lngName = Path.GetFileNameWithoutExtension(fileName);
                    localizedValues[LanguageTools.LanguageFromIsoCode(lngName)] = ReadAllLines(fileName).ToList();
                }
            }
        }

        private static void SaveLocalizationFile()
        {
            // Save to the file only if we are in editor
#if UNITY_EDITOR
            UnityEditor.AssetDatabase.Refresh();
            
            // Save the values for each language
            File.WriteAllLines(Path.Combine(GetLanguageFilesPath(), KEYS_FILE_NAME), Keys);
            foreach (var language in localizedValues.Keys)
            {
                File.WriteAllLines(
                    Path.Combine(GetLanguageFilesPath(), $"{LanguageTools.IsoCodeFromLanguage(language)}.txt"),
                    localizedValues[language]
                );
            }
            
            // Cache the languages to `AVAILABLE_LANGUAGES_NAME`
            File.WriteAllLines(
                Path.Combine(GetLanguageFilesPath(), AVAILABLE_LANGUAGES_NAME),
                LocalizedValues.Keys.Select(l => $"{LanguageTools.IsoCodeFromLanguage(l)}.txt")
            );
#endif
            
            // If the change was made in play mode, trigger the event.
            if (Application.isPlaying)
                OnLanguageChange?.Invoke();
        }

        /// <summary>
        /// Tries to change the current language
        /// </summary>
        /// <param name="language">desired language</param>
        /// <returns>returns true if change was successful, else returns false</returns>
        public static bool SetCurrentLanguage(Language language)
        {
            if (!LocalizedValues.ContainsKey(language)) return false;

            currentLanguage = language;
            OnLanguageChange?.Invoke();

            return true;
        }
        
        public static Language GetCurrentLanguage() => currentLanguage;

        /// <summary>
        /// Saves the current language to <c>PlayerPrefs</c>, so <see cref="LoadSavedOrSystemLanguage"/> can pick it the next
        /// time the game starts. Call it when the player chooses a language.
        /// </summary>
        public static void SaveCurrentLanguage()
        {
            PlayerPrefs.SetString(SavedLanguageKey, LanguageTools.IsoCodeFromLanguage(currentLanguage));
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Switches to the language saved with <see cref="SaveCurrentLanguage"/>. If there isn't one, switches to the language
        /// of the player's system, and if the project doesn't have that either, to the given default language. Call it once
        /// when the game starts, the package never calls it by itself.
        /// </summary>
        /// <param name="defaultLanguage">Language to use if the project has neither the saved nor the system language</param>
        /// <returns>the current language after the switch</returns>
        public static Language LoadSavedOrSystemLanguage(Language defaultLanguage=Language.English)
        {
            var savedCode = PlayerPrefs.GetString(SavedLanguageKey, "");
            var savedLanguage = LanguageTools.LanguageFromIsoCode(savedCode);

            // `LanguageFromIsoCode` returns the first language for an unknown code, so make sure the code really matches.
            var isSavedLanguageValid = LanguageTools.IsoCodeFromLanguage(savedLanguage) == savedCode;

            if (!isSavedLanguageValid || !SetCurrentLanguage(savedLanguage))
            {
                var systemLanguage = LanguageTools.LanguageFromSystemLanguage(Application.systemLanguage);
                if (!SetCurrentLanguage(systemLanguage)) SetCurrentLanguage(defaultLanguage);
            }

            return currentLanguage;
        }

        /// <summary>
        /// Returns the count of languages that currently exist in the project
        /// </summary>
        /// <returns>Count of languages</returns>
        public static int GetLanguageCount() => LocalizedValues.Keys.Count;

        /// <summary>
        /// Returns a list of languages that currently exist in the project
        /// </summary>
        /// <returns>Array of languages</returns>
        public static Language[] GetAvailableLanguages() => LocalizedValues.Keys.ToArray();

        public static bool DoesContainKey(string key) => GetIndexOfKey(key) != -1;

        /// <summary>
        /// Returns the row index of the given key in the localization csv.
        /// </summary>
        /// <param name="key"></param>
        /// <returns>row index of the key, -1 if could find the key</returns>
        private static int GetIndexOfKey(string key) => Keys.IndexOf(key);

        /// <summary>
        /// Tries adding a new language to the project, returns true if successful
        /// </summary>
        /// <param name="language">Language to add</param>
        /// <returns>true if successful</returns>
        public static bool AddLanguage(Language language)
        {
            if (GetAvailableLanguages().Contains(language)) return false;

            var newValues = new List<string>();
            for (var i = 0; i < Keys.Count; i++) newValues.Add("");
            
            LocalizedValues.Add(language, newValues);
            
            SaveLocalizationFile();
            return true;
        }

        /// <summary>
        /// Tries to removes the given language from the project, return true if successful
        /// </summary>
        /// <param name="language">language to remove</param>
        public static bool RemoveLanguage(Language language)
        {
            if (!GetAvailableLanguages().Contains(language)) return false;

            LocalizedValues.Remove(language);
            SaveLocalizationFile();
            return true;
        }
        
        /// <summary>
        /// Reads all files again and refreshes Unity's asset database.
        /// </summary>
        public static void RefreshAll(bool forceReadLocFile=false)
        {
#if UNITY_EDITOR
            UnityEditor.AssetDatabase.Refresh();
#endif
            if (forceReadLocFile) ReadLocalizationFile();
        }

        public delegate void LanguageChange();
        public static event LanguageChange OnLanguageChange;

        /// <summary>
        /// Returns dictionary where each key is the language and the value is the localization percentage of the language.
        /// </summary>
        /// <returns>a dictionary where each key is the language and the value is the localization percentage of the language.</returns>
        public static Dictionary<Language, float> GetLocalizationPercentages()
        {
            var dict = new Dictionary<Language, float>();
            
            foreach (var language in GetAvailableLanguages())
            {
                var lines = LocalizedValues[language];
                var localizationPercentage = 100f * lines.Count(line => !string.IsNullOrWhiteSpace(line)) / lines.Count;

                // Round `localizationPercentage` to 2 decimal places
                dict.Add(language, (float) Math.Round((decimal) localizationPercentage, 2));
            }

            return dict;
        }
    }
}
