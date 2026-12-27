using System;
using NaughtyAttributes;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Espale.Utilities.Audio
{
    /// <summary>
    /// A sound to play with <see cref="AudioManager"/>: one of its clips picked at random, at a pitch picked from its
    /// range. It is plain data, so you can put it in any component or asset. A sound with no clips plays nothing.
    /// </summary>
    [Serializable]
    public class Sound
    {
        /// <summary>One of these is picked at random each time the sound plays.</summary>
        [Tooltip("One is picked at random each time the sound plays.")]
        public AudioClip[] clips = Array.Empty<AudioClip>();

        /// <summary>How loud the sound is, between 0 and 1.</summary>
        [Range(0f, 1f)] public float volume = 1f;

        /// <summary>The lowest and the highest pitch. One in between is picked at random each time the sound plays.</summary>
        [Tooltip("Picked at random between the two each time the sound plays. 1 for both keeps the clip as it is.")]
        [MinMaxSlider(0f, 2f)] public Vector2 pitchRange = Vector2.one;

        /// <summary>
        /// Seconds after playing in which the sound doesn't play again, for a sound that many things can trigger at once.
        /// </summary>
        [Tooltip("Seconds after playing in which the sound doesn't play again.")]
        [Min(0f)] public float cooldown;

        /// <summary>Whether there is at least one clip to play.</summary>
        public bool HasClips
        {
            get
            {
                if (clips == null) return false;
                foreach (var clip in clips)
                    if (clip) return true;
                return false;
            }
        }

        /// <summary>
        /// Picks one of the clips at random. Empty slots are skipped.
        /// </summary>
        /// <returns>The clip, or <c>null</c> if there are none.</returns>
        public AudioClip PickClip()
        {
            if (clips == null) return null;

            var count = 0;
            foreach (var clip in clips)
                if (clip) count++;
            if (count == 0) return null;

            var pick = Random.Range(0, count);
            foreach (var clip in clips)
                if (clip && pick-- == 0) return clip;
            return null;
        }

        /// <summary>
        /// Picks a pitch at random from <see cref="pitchRange"/>.
        /// </summary>
        public float PickPitch() => Random.Range(pitchRange.x, pitchRange.y);
    }
}
