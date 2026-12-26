using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Espale.Utilities
{
    /// <summary>
    /// How <see cref="SaveUtilities"/> writes a value to its file.
    /// </summary>
    public enum SaveFormat
    {
        /// <summary>
        /// .NET's <c>BinaryFormatter</c>, in a <c>.save</c> file. The default, so existing games keep reading their saves.
        /// </summary>
        Binary = 0,

        /// <summary>
        /// Unity's <see cref="JsonUtility"/>, in a <c>.json</c> file. Recommended for new saves, because reading a
        /// tampered binary file can run code.
        /// </summary>
        Json = 1
    }

    /// <summary>
    /// Saves values and raw bytes to files under <c>Application.persistentDataPath/saves</c>. File names can contain
    /// <c>/</c> to group saves into folders.
    /// </summary>
    /// <remarks>
    /// Every save is written to a <c>.new</c> file first and then swapped in, so a crash or a failed save leaves the
    /// previous file as it was.
    /// </remarks>
    public static class SaveUtilities
    {
        private const string BYTES_EXTENSION = ".bytes";
        private const string TEMP_EXTENSION = ".new";

        private static string SavesDirectory => Application.persistentDataPath + "/saves";

        /// <summary>
        /// What writes and reads each format. To add a format, add it to <see cref="SaveFormat"/>, implement
        /// <see cref="ISaveSerializer"/> and list it here.
        /// </summary>
        private static readonly Dictionary<SaveFormat, ISaveSerializer> Serializers = new Dictionary<SaveFormat, ISaveSerializer>
        {
            { SaveFormat.Binary, new BinarySaveSerializer() },
            { SaveFormat.Json, new JsonSaveSerializer() }
        };

        #region Values

        /// <summary>
        /// Saves a value in the <see cref="SaveFormat.Binary"/> format. Throws if the value can't be written.
        /// </summary>
        /// <param name="fileName">The name of the save, without an extension</param>
        /// <param name="value">The value to save. <c>null</c> is not saved</param>
        public static void SaveValue<T>(string fileName, T value) => SaveValue(fileName, value, SaveFormat.Binary);

        /// <summary>
        /// Saves a value in the given format. Throws if the value can't be written.
        /// </summary>
        /// <remarks>
        /// <see cref="SaveFormat.Json"/> follows <see cref="JsonUtility"/>'s rules: your own types need
        /// <c>[Serializable]</c>, and only public or <c>[SerializeField]</c> fields are saved. Dictionaries and
        /// properties aren't saved, and items of a list are saved as the list's type, so the fields of a subclass in a
        /// list of its base class are lost.
        /// </remarks>
        /// <param name="fileName">The name of the save, without an extension</param>
        /// <param name="value">The value to save. <c>null</c> is not saved</param>
        /// <param name="format">The format to write. Read the value back with the same one</param>
        public static void SaveValue<T>(string fileName, T value, SaveFormat format)
        {
            if (value == null)
            {
                BetterDebug.LogWarning("Tried to save a null value to the \"" + fileName + "\" save file");
                return;
            }

            var serializer = GetSerializer(format);
            WriteFile(GetPath(fileName, serializer.Extension), serializer.Serialize(value));
        }

        /// <summary>
        /// Reads a value saved in the <see cref="SaveFormat.Binary"/> format. Throws if the file is broken.
        /// </summary>
        /// <param name="fileName">The name of the save, without an extension</param>
        /// <param name="defaultValue">Returned when there is no such file</param>
        public static T ReadValue<T>(string fileName, T defaultValue) => ReadValue(fileName, defaultValue, SaveFormat.Binary);

        /// <summary>
        /// Reads a value saved in the given format.
        /// </summary>
        /// <remarks>
        /// Only the given format's file is read. <see cref="SaveFormat.Json"/> never opens a binary save, because those can
        /// run code, so a game that switches to JSON has to migrate its old saves itself. A broken file logs a
        /// warning and returns <paramref name="defaultValue"/>, except a broken binary file, which throws.
        /// </remarks>
        /// <param name="fileName">The name of the save, without an extension</param>
        /// <param name="defaultValue">Returned when there is no such file</param>
        /// <param name="format">The format the value was saved in</param>
        public static T ReadValue<T>(string fileName, T defaultValue, SaveFormat format)
        {
            var serializer = GetSerializer(format);
            var path = GetPath(fileName, serializer.Extension);

            try
            {
                return File.Exists(path) ? serializer.Deserialize<T>(File.ReadAllBytes(path)) : defaultValue;
            }
            // Broken binary saves have always thrown, and existing games handle that themselves.
            catch (Exception e) when (format != SaveFormat.Binary)
            {
                LogBrokenFile(fileName, e);
                return defaultValue;
            }
        }

        /// <summary>
        /// Deletes a value saved in the <see cref="SaveFormat.Binary"/> format.
        /// </summary>
        /// <param name="fileName">The name of the save, without an extension</param>
        public static void ClearValue(string fileName) => ClearValue(fileName, SaveFormat.Binary);

        /// <summary>
        /// Deletes a value saved in the given format. To delete everything under a name, use <see cref="Delete"/>.
        /// </summary>
        /// <param name="fileName">The name of the save, without an extension</param>
        /// <param name="format">The format the value was saved in</param>
        public static void ClearValue(string fileName, SaveFormat format) => DeleteFile(GetPath(fileName, GetSerializer(format).Extension));

        #endregion

        #region Bytes

        /// <summary>
        /// Saves raw bytes to a <c>.bytes</c> file, for pictures and other big data. Throws if they can't be written.
        /// </summary>
        /// <param name="fileName">The name of the save, without an extension</param>
        /// <param name="bytes">The bytes to save. <c>null</c> is not saved</param>
        public static void SaveBytes(string fileName, byte[] bytes)
        {
            if (bytes == null)
            {
                BetterDebug.LogWarning("Tried to save null bytes to the \"" + fileName + "\" save file");
                return;
            }

            WriteFile(GetPath(fileName, BYTES_EXTENSION), bytes);
        }

        /// <summary>
        /// Reads bytes saved with <see cref="SaveBytes"/>.
        /// </summary>
        /// <param name="fileName">The name of the save, without an extension</param>
        /// <returns>The bytes, or <c>null</c> if there is no such file or it can't be read</returns>
        public static byte[] ReadBytes(string fileName)
        {
            var path = GetPath(fileName, BYTES_EXTENSION);

            try
            {
                return File.Exists(path) ? File.ReadAllBytes(path) : null;
            }
            catch (Exception e)
            {
                LogBrokenFile(fileName, e);
                return null;
            }
        }

        #endregion

        #region Files

        /// <summary>
        /// Whether anything is saved under the given name: a value in any format, or bytes.
        /// </summary>
        /// <param name="fileName">The name of the save, without an extension</param>
        public static bool Exists(string fileName)
        {
            foreach (var format in Serializers.Keys)
            {
                if (Exists(fileName, format)) return true;
            }

            return File.Exists(GetPath(fileName, BYTES_EXTENSION));
        }

        /// <summary>
        /// Whether a value is saved under the given name in the given format.
        /// </summary>
        /// <param name="fileName">The name of the save, without an extension</param>
        /// <param name="format">The format to look for</param>
        public static bool Exists(string fileName, SaveFormat format) => File.Exists(GetPath(fileName, GetSerializer(format).Extension));

        /// <summary>
        /// Deletes everything saved under the given name: the value in every format, and the bytes.
        /// </summary>
        /// <param name="fileName">The name of the save, without an extension</param>
        public static void Delete(string fileName)
        {
            foreach (var format in Serializers.Keys)
                ClearValue(fileName, format);

            DeleteFile(GetPath(fileName, BYTES_EXTENSION));
        }

        /// <summary>
        /// Deletes a folder of saves with everything in it, subfolders included. Does nothing if there is no such folder.
        /// </summary>
        /// <param name="folder">The folder, like <c>slot1</c>. Must be inside the saves folder, and not the saves folder itself</param>
        public static void DeleteFolder(string folder)
        {
            var root = Path.GetFullPath(SavesDirectory) + Path.DirectorySeparatorChar;
            var path = Path.GetFullPath(root + folder).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

            // An empty name would delete every save, and ".." could reach outside of the saves.
            if (string.IsNullOrWhiteSpace(folder) || !path.StartsWith(root, StringComparison.Ordinal))
                throw new ArgumentException($"\"{folder}\" is not a folder inside the saves folder.", nameof(folder));

            if (Directory.Exists(path)) Directory.Delete(path, true);
        }

        /// <summary>
        /// Lists the saves in a folder, sorted by name, without their extensions. Subfolders and unfinished
        /// <c>.new</c> files are skipped, and a name saved in more than one format is listed once.
        /// </summary>
        /// <param name="folder">The folder, like <c>slot1</c>. Leave it empty for saves that aren't in a folder</param>
        /// <returns>The names without the folder, so read one with <c>folder + "/" + name</c></returns>
        public static string[] GetNames(string folder = "")
        {
            var path = SavesDirectory + "/" + folder;
            if (!Directory.Exists(path)) return Array.Empty<string>();

            var names = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var file in Directory.GetFiles(path))
            {
                if (IsSaveExtension(Path.GetExtension(file)))
                    names.Add(Path.GetFileNameWithoutExtension(file));
            }

            var result = new string[names.Count];
            names.CopyTo(result);
            return result;
        }

        private static string GetPath(string fileName, string extension) => SavesDirectory + "/" + fileName + extension;

        private static ISaveSerializer GetSerializer(SaveFormat format) =>
            Serializers.TryGetValue(format, out var serializer)
                ? serializer
                : throw new ArgumentOutOfRangeException(nameof(format), format, "Unknown save format.");

        private static bool IsSaveExtension(string extension)
        {
            foreach (var serializer in Serializers.Values)
            {
                if (serializer.Extension == extension) return true;
            }

            return extension == BYTES_EXTENSION;
        }

        /// <summary>
        /// Writes to a temporary file and swaps it in once it's complete, so the old file survives anything that goes wrong.
        /// </summary>
        private static void WriteFile(string path, byte[] bytes)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));

            var tempPath = path + TEMP_EXTENSION;
            using (var stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write))
            {
                stream.Write(bytes, 0, bytes.Length);

                // Make sure it's on the disk before it replaces the old file.
                stream.Flush(true);
            }

            if (File.Exists(path)) File.Replace(tempPath, path, null);
            else File.Move(tempPath, path);
        }

        private static void DeleteFile(string path)
        {
            if (File.Exists(path)) File.Delete(path);
        }

        // Not BetterDebug, which is silent in builds.
        private static void LogBrokenFile(string fileName, Exception e) =>
            Debug.LogWarning($"Could not read the \"{fileName}\" save file, using the default value instead.\n{e}");

        #endregion

        public class SemanticVersionData : IEquatable<SemanticVersionData>, IComparable<SemanticVersionData>
        {
            public string semVer;

            public int Major => int.Parse(semVer.Split('.')[0]);
            public int Minor => int.Parse(semVer.Split('.')[1]);
            public int Patch => int.Parse(semVer.Split('.')[2]);
    
            public SemanticVersionData(string semVer) => this.semVer = semVer;

            public bool Equals(SemanticVersionData other) => other != null && semVer == other.semVer;

            public int CompareTo(SemanticVersionData other)
            {
                if (Major < other.Major) return -1;
                if (Major > other.Major) return 1;
        
                if (Minor < other.Minor) return -1;
                if (Minor > other.Minor) return 1;
        
                if (Patch < other.Patch) return -1;
                if (Patch > other.Patch) return 1;

                return 0;
            }
        }
    }
}
