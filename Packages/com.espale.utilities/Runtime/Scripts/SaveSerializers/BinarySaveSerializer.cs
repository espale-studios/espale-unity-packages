using System.IO;
using System.Runtime.Serialization.Formatters.Binary;

namespace Espale.Utilities
{
    /// <summary>
    /// <see cref="SaveFormat.Binary"/>, with .NET's <see cref="BinaryFormatter"/>. Reading a tampered file can run code.
    /// </summary>
    internal sealed class BinarySaveSerializer : ISaveSerializer
    {
        public string Extension => ".save";

        public byte[] Serialize<T>(T value)
        {
            using var stream = new MemoryStream();
            new BinaryFormatter().Serialize(stream, value);
            return stream.ToArray();
        }

        public T Deserialize<T>(byte[] bytes)
        {
            using var stream = new MemoryStream(bytes);
            return (T) new BinaryFormatter().Deserialize(stream);
        }
    }
}
