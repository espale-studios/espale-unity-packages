using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace Espale.Utilities
{
    /// <summary>
    /// <see cref="SaveFormat.Json"/>, with Unity's <see cref="JsonUtility"/>.
    /// </summary>
    internal sealed class JsonSaveSerializer : ISaveSerializer
    {
        /// <summary>
        /// JsonUtility can't write a plain number, string or list on its own, so every value is wrapped in this.
        /// </summary>
        [Serializable]
        private class Wrapper<T>
        {
            public T value;
        }

        public string Extension => ".json";

        public byte[] Serialize<T>(T value)
        {
            var json = JsonUtility.ToJson(new Wrapper<T> { value = value }, true);

            // JsonUtility silently skips what it can't write, which would look like a successful save.
            if (json.IndexOf("\"value\"", StringComparison.Ordinal) < 0)
                throw new NotSupportedException($"JsonUtility can't save the type {typeof(T)}. Mark it [Serializable], or put it in a [Serializable] class if it's a dictionary, nullable or nested list.");

            return Encoding.UTF8.GetBytes(json);
        }

        public T Deserialize<T>(byte[] bytes)
        {
            // A text editor can add a byte order mark, which JsonUtility doesn't accept.
            var json = Encoding.UTF8.GetString(bytes).TrimStart('\uFEFF');

            var wrapper = JsonUtility.FromJson<Wrapper<T>>(json);
            if (wrapper == null || wrapper.value == null) throw new InvalidDataException("The file has no value in it.");

            return wrapper.value;
        }
    }
}
