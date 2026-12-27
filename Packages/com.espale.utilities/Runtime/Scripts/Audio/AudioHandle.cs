using System;

namespace Espale.Utilities.Audio
{
    /// <summary>
    /// A sound playing through <see cref="AudioManager"/>, for example to stop a loop later. It is safe to use after the
    /// sound ended, and one that never played does nothing.
    /// </summary>
    public readonly struct AudioHandle : IEquatable<AudioHandle>
    {
        internal readonly int id;
        internal AudioHandle(int id) => this.id = id;

        /// <summary>A handle to no sound.</summary>
        public static readonly AudioHandle None = default;

        /// <summary>Whether a sound was started. It stays <c>true</c> after the sound ends.</summary>
        public bool IsValid => id != 0;

        /// <summary>
        /// Whether the sound is still on. Also <c>true</c> while it is paused or delayed, <c>false</c> once it fades out.
        /// </summary>
        public bool IsPlaying => AudioManager.IsPlaying(this);

        /// <summary>
        /// Stops the sound.
        /// </summary>
        /// <param name="fadeOut">Seconds it takes to fade out. The time scale doesn't change it.</param>
        public void Stop(float fadeOut = 0f) => AudioManager.Stop(this, fadeOut);

        /// <summary>
        /// Turns the sound up or down while it plays, for example a loop that follows an engine.
        /// </summary>
        /// <param name="scale">Multiplies the sound's own volume.</param>
        public void SetVolume(float scale) => AudioManager.SetVolume(this, scale);

        /// <summary>
        /// Pans the sound while it plays. Only for sounds without a position, the others are panned by where they are.
        /// </summary>
        /// <param name="pan">From -1 (left) to 1 (right).</param>
        public void SetPan(float pan) => AudioManager.SetPan(this, pan);

        /// <inheritdoc/>
        public bool Equals(AudioHandle other) => id == other.id;
        /// <inheritdoc/>
        public override bool Equals(object obj) => obj is AudioHandle other && Equals(other);
        /// <inheritdoc/>
        public override int GetHashCode() => id;
        /// <summary>Whether two handles are of the same sound.</summary>
        public static bool operator ==(AudioHandle a, AudioHandle b) => a.id == b.id;
        /// <summary>Whether two handles are of different sounds.</summary>
        public static bool operator !=(AudioHandle a, AudioHandle b) => a.id != b.id;
    }
}
