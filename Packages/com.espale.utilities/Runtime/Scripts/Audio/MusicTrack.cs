using System;
using UnityEngine;

namespace Espale.Utilities.Audio
{
    /// <summary>
    /// A piece of music for <see cref="MusicPlayer"/>, with an optional intro.
    /// </summary>
    [Serializable]
    public class MusicTrack
    {
        /// <summary>
        /// Optional, played once before <see cref="clip"/>, which follows with no gap. It plays at full volume from its
        /// start, so any fade in has to be part of the file.
        /// </summary>
        [Tooltip("Optional, played once before the clip, which follows with no gap. It isn't faded in.")]
        public AudioClip intro;

        /// <summary>The music itself, which loops.</summary>
        [Tooltip("The music itself, which loops.")]
        public AudioClip clip;

        /// <summary>How loud the track is, between 0 and 1.</summary>
        [Range(0f, 1f)] public float volume = 1f;
    }
}
