namespace Espale.Utilities
{
    /// <summary>
    /// Turns values into a file's contents and back, for one <see cref="SaveFormat"/>. <see cref="SaveUtilities"/> picks
    /// the serializer and handles the files.
    /// </summary>
    internal interface ISaveSerializer
    {
        /// <summary>
        /// The extension of the format's files, with the dot. Must be different for every format.
        /// </summary>
        string Extension { get; }

        /// <summary>
        /// Returns the file contents for a value that isn't <c>null</c>. Throws if the value can't be saved.
        /// </summary>
        byte[] Serialize<T>(T value);

        /// <summary>
        /// Returns the value in the file contents. Throws if they are broken.
        /// </summary>
        T Deserialize<T>(byte[] bytes);
    }
}
