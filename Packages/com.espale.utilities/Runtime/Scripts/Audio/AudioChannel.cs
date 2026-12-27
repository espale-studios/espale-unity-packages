using System;
using UnityEngine;
using UnityEngine.Audio;

namespace Espale.Utilities.Audio
{
    /// <summary>
    /// What stops an <see cref="AudioChannel"/>'s sounds for a while.
    /// </summary>
    public enum AudioPauseMode
    {
        /// <summary>The sounds pause while <c>AudioListener.pause</c> is on.</summary>
        WithListener = 0,
        /// <summary>The sounds pause while <c>AudioListener.pause</c> is on or <c>Time.timeScale</c> is 0.</summary>
        WithTimeScale = 1,
        /// <summary>The sounds never pause, e.g. for a pause menu's own.</summary>
        Never = 2,
    }

    /// <summary>
    /// How an <see cref="AudioChannel"/> plays sounds that have a position.
    /// </summary>
    public enum SoundPlacement
    {
        /// <summary>
        /// Panned left or right by where the position shows on the screen. The distance to the camera changes nothing.
        /// </summary>
        ScreenPan = 0,
        /// <summary>In 3D, from the position to the <c>AudioListener</c>.</summary>
        World3D = 1,
    }

    /// <summary>
    /// How a kind of sound plays, e.g. the UI's, the effects' or the ambience's. Make one for each kind and pass it to
    /// <see cref="AudioManager"/>. Changes to it reach the sounds that are already playing.
    /// </summary>
    /// <remarks>
    /// A channel is told apart by its instance. Unity makes a copy for every field that holds one, so keep each channel in
    /// one place and read it from there.
    /// </remarks>
    [Serializable]
    public class AudioChannel
    {
        /// <summary>The mixer group the sounds play through. Optional.</summary>
        [Tooltip("The mixer group the sounds play through. Leave it empty to play without a mixer.")]
        public AudioMixerGroup mixerGroup;

        /// <summary>How loud the channel is, on top of each sound's own volume.</summary>
        [Range(0f, 1f)] public float volume = 1f;

        /// <summary>What pauses the channel's sounds.</summary>
        [Tooltip("What pauses the channel's sounds.")]
        public AudioPauseMode pause = AudioPauseMode.WithListener;

        /// <summary>How sounds with a position play.</summary>
        [Tooltip("How sounds with a position play: panned by where they show on the screen, or in 3D.")]
        public SoundPlacement placement = SoundPlacement.ScreenPan;

        /// <summary>For <see cref="SoundPlacement.World3D"/>: up to this distance a sound plays at its full volume.</summary>
        [Tooltip("Only for World 3D: up to this distance a sound plays at its full volume.")]
        [Min(0f)] public float minDistance = 1f;

        /// <summary>For <see cref="SoundPlacement.World3D"/>: past this distance a sound doesn't get any quieter.</summary>
        [Tooltip("Only for World 3D: past this distance a sound doesn't get any quieter.")]
        [Min(0f)] public float maxDistance = 500f;

        /// <summary>
        /// Whether the channel's sounds always play and don't count towards the manager's limit of sounds at once. For a few
        /// long loops, such as the ambience, that must not be skipped or take the place of short sounds.
        /// </summary>
        [Tooltip("The channel's sounds always play, and don't count towards the Audio Manager's Max Voices. For a few long loops.")]
        public bool ignoreVoiceLimit;

        /// <summary>
        /// Pitch on top of each sound's own, set from code. For example, to slow the game's sounds down with the game.
        /// </summary>
        [NonSerialized] public float pitch = 1f;

        /// <summary>
        /// How loud a sound is at a position, between 0 and 1, set from code. It applies to every sound with a position, and
        /// replaces the distance falloff of <see cref="SoundPlacement.World3D"/>. <c>null</c> turns it off.
        /// </summary>
        [NonSerialized] public Func<Vector3, float> gainAt;
    }
}
