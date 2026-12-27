using System.Collections.Generic;
using UnityEngine;

namespace Espale.Utilities.Audio
{
    /// <summary>
    /// Plays sounds from a pool of audio sources. Call its static methods from anywhere, no setup is needed: it creates
    /// itself on first use and lasts for the whole game.
    /// </summary>
    /// <remarks>
    /// To change the settings, put this component on an object of its own in your first scene, or on a prefab you create
    /// at startup. The manager keeps that object through scene loads and destroys a second one.
    /// </remarks>
    [DisallowMultipleComponent]
    [AddComponentMenu("Espale Studios/Audio/Audio Manager")]
    public class AudioManager : MonoBehaviour
    {
        private const float MIN_PITCH = .01f;
        private const int COOLDOWNS_BEFORE_CLEANUP = 128;

        private static AudioManager instance;
        private static bool isQuitting;
        // Static, so a handle never fits a sound of a later manager.
        private static int nextId = 1;
        private static AnimationCurve flatRolloff;

        [Tooltip("Scales every sound. Above 1 it brings up the quieter ones, a sound can't play louder than its clip.")]
        [SerializeField, Min(0f)] private float volume = 1f;
        [Tooltip("For sounds played without a channel.")]
        [SerializeField] private AudioChannel defaultChannel = new();

        [Header("Pool")]
        [Tooltip("Audio sources made up front. More are made when they are all in use.")]
        [SerializeField, Min(0)] private int initialPoolSize = 12;
        [Tooltip("At most this many sounds play at once. A new one past it is skipped. Channels can opt out of it.")]
        [SerializeField, Min(1)] private int maxVoices = 32;

        [Header("Screen Panning")]
        [Tooltip("How far left or right a sound is panned at the screen's edges. 0 keeps it centered.")]
        [SerializeField, Range(0f, 1f)] private float screenPanAmount = .4f;

        private readonly List<AudioSource> pool = new();
        private readonly List<Voice> voices = new();
        private readonly Dictionary<Sound, float> lastPlayTimes = new();
        private readonly List<Sound> expiredCooldowns = new();
        private bool isAutoCreated;

        private class Voice
        {
            public int id;
            public AudioSource source;
            public AudioChannel channel;
            public float volume;
            public float volumeScale = 1f;
            public float pitch;

            public bool hasPosition;
            public bool follows;
            public Transform target;
            public Vector3 offset;
            public bool hasFlatRolloff;

            public bool isHeld;
            public float delayLeft;
            // Seconds of the clip left to play.
            public float clipLeft;

            public bool isFadingOut;
            public float fadeStartTime;
            public float fadeDuration;
        }

        #region Static API

        /// <summary>
        /// Scales every sound. Above 1 it brings up the quieter ones, as a sound can't play louder than its clip.
        /// </summary>
        public static float Volume
        {
            get
            {
                var manager = GetInstance();
                return manager ? manager.volume : 1f;
            }
            set
            {
                var manager = GetInstance();
                if (manager) manager.volume = Mathf.Max(0f, value);
            }
        }

        /// <summary>
        /// The channel of sounds that are played without one. <c>null</c> outside of play mode.
        /// </summary>
        public static AudioChannel DefaultChannel
        {
            get
            {
                var manager = GetInstance();
                return manager ? manager.defaultChannel : null;
            }
        }

        /// <summary>
        /// Plays a sound with no position, for example a button's click.
        /// </summary>
        /// <param name="sound">The sound to play. Nothing plays if it is <c>null</c> or has no clips.</param>
        /// <param name="channel">How it plays. <c>null</c> uses <see cref="DefaultChannel"/>.</param>
        /// <param name="loop">Whether it repeats until it is stopped.</param>
        /// <param name="pitch">On top of the sound's own pitch.</param>
        /// <param name="volume">On top of the sound's own volume.</param>
        /// <param name="delay">Seconds until it starts. A delayed sound skips the cooldown, so you can queue a series.</param>
        /// <returns>
        /// A handle to the sound, or <see cref="AudioHandle.None"/> if it was skipped because of its cooldown or the voice
        /// limit.
        /// </returns>
        public static AudioHandle Play(Sound sound, AudioChannel channel = null, bool loop = false, float pitch = 1f,
            float volume = 1f, float delay = 0f)
        {
            var manager = GetInstance();
            return manager ? manager.PlaySound(sound, channel, false, null, default, loop, pitch, volume, delay)
                : AudioHandle.None;
        }

        /// <summary>
        /// Plays a sound at a position in the world, panned or in 3D as <see cref="AudioChannel.placement"/> says.
        /// </summary>
        /// <param name="sound">The sound to play. Nothing plays if it is <c>null</c> or has no clips.</param>
        /// <param name="position">Where it plays, in world space.</param>
        /// <param name="channel">How it plays. <c>null</c> uses <see cref="DefaultChannel"/>.</param>
        /// <param name="loop">Whether it repeats until it is stopped.</param>
        /// <param name="pitch">On top of the sound's own pitch.</param>
        /// <param name="volume">On top of the sound's own volume.</param>
        /// <param name="delay">Seconds until it starts. A delayed sound skips the cooldown, so you can queue a series.</param>
        /// <returns>
        /// A handle to the sound, or <see cref="AudioHandle.None"/> if it was skipped because of its cooldown or the voice
        /// limit.
        /// </returns>
        public static AudioHandle PlayAt(Sound sound, Vector3 position, AudioChannel channel = null, bool loop = false,
            float pitch = 1f, float volume = 1f, float delay = 0f)
        {
            var manager = GetInstance();
            return manager ? manager.PlaySound(sound, channel, true, null, position, loop, pitch, volume, delay)
                : AudioHandle.None;
        }

        /// <summary>
        /// Plays a sound that follows <paramref name="target"/>, and stops when the target is destroyed.
        /// </summary>
        /// <param name="sound">The sound to play. Nothing plays if it is <c>null</c> or has no clips.</param>
        /// <param name="target">What it follows.</param>
        /// <param name="channel">How it plays. <c>null</c> uses <see cref="DefaultChannel"/>.</param>
        /// <param name="loop">Whether it repeats until it is stopped.</param>
        /// <param name="pitch">On top of the sound's own pitch.</param>
        /// <param name="volume">On top of the sound's own volume.</param>
        /// <param name="delay">Seconds until it starts. A delayed sound skips the cooldown, so you can queue a series.</param>
        /// <param name="offset">Where it plays, in the target's local space.</param>
        /// <returns>
        /// A handle to the sound, or <see cref="AudioHandle.None"/> if it was skipped because of its cooldown or the voice
        /// limit.
        /// </returns>
        public static AudioHandle PlayOn(Sound sound, Transform target, AudioChannel channel = null, bool loop = false,
            float pitch = 1f, float volume = 1f, float delay = 0f, Vector3 offset = default)
        {
            if (!target) return AudioHandle.None;
            var manager = GetInstance();
            return manager ? manager.PlaySound(sound, channel, true, target, offset, loop, pitch, volume, delay)
                : AudioHandle.None;
        }

        /// <summary>
        /// Plays a single clip with no position, for when there is no <see cref="Sound"/> at hand.
        /// </summary>
        /// <param name="clip">The clip to play. Nothing plays if it is <c>null</c>.</param>
        /// <param name="channel">How it plays. <c>null</c> uses <see cref="DefaultChannel"/>.</param>
        /// <param name="volume">How loud it is, between 0 and 1.</param>
        /// <param name="pitch">The clip's pitch, 1 keeps it as it is.</param>
        /// <param name="loop">Whether it repeats until it is stopped.</param>
        /// <returns>A handle to the sound, or <see cref="AudioHandle.None"/> if the voice limit was reached.</returns>
        public static AudioHandle PlayClip(AudioClip clip, AudioChannel channel = null, float volume = 1f, float pitch = 1f,
            bool loop = false)
        {
            var manager = GetInstance();
            return manager ? manager.StartVoice(clip, channel, false, null, default, loop, pitch, volume, 0f)
                : AudioHandle.None;
        }

        /// <summary>
        /// Stops every sound of a channel, or all of them.
        /// </summary>
        /// <param name="channel">The channel to stop. <c>null</c> stops every channel's sounds.</param>
        /// <param name="fadeOut">Seconds the sounds take to fade out. The time scale doesn't change it.</param>
        public static void StopAll(AudioChannel channel = null, float fadeOut = 0f)
        {
            if (!instance) return;
            for (var i = instance.voices.Count - 1; i >= 0; i--)
            {
                var voice = instance.voices[i];
                if (channel == null || voice.channel == channel) instance.StopVoice(voice, fadeOut);
            }
        }

        internal static bool IsPlaying(AudioHandle handle) => FindVoice(handle) is { isFadingOut: false };

        internal static void Stop(AudioHandle handle, float fadeOut)
        {
            var voice = FindVoice(handle);
            if (voice != null) instance.StopVoice(voice, fadeOut);
        }

        internal static void SetVolume(AudioHandle handle, float scale)
        {
            var voice = FindVoice(handle);
            if (voice == null) return;

            voice.volumeScale = Mathf.Max(0f, scale);
            // Right away, so a sound that starts quiet doesn't play its first moments at full volume.
            if (voice.source) instance.UpdateSource(voice);
        }

        internal static void SetPan(AudioHandle handle, float pan)
        {
            var voice = FindVoice(handle);
            if (voice == null || voice.hasPosition || !voice.source) return;

            // Nothing else pans a sound without a position, so it stays until the source is used for another sound.
            voice.source.panStereo = Mathf.Clamp(pan, -1f, 1f);
        }

        #endregion

        #region Lifetime

        // Statics outlive play mode when domain reload is turned off.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            isQuitting = false;
            Application.quitting -= OnQuitting;
            Application.quitting += OnQuitting;
        }

        private static void OnQuitting() => isQuitting = true;

        private static AudioManager GetInstance()
        {
            if (instance) return instance;
            if (isQuitting || !Application.isPlaying) return null;

            var manager = new GameObject("Audio Manager").AddComponent<AudioManager>();
            manager.isAutoCreated = true;
            return manager;
        }

        private void Awake()
        {
            if (instance && instance != this)
            {
                if (!instance.isAutoCreated)
                {
                    Destroy(gameObject);
                    return;
                }
                // Something played before this one was loaded. This one has the project's settings, so it takes over.
                TakeOver(instance);
            }

            instance = this;
            if (transform.parent) transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
            while (pool.Count + voices.Count < initialPoolSize) pool.Add(CreateSource());
        }

        private void OnEnable() => AudioSettings.OnAudioConfigurationChanged += OnAudioConfigurationChanged;
        private void OnDisable() => AudioSettings.OnAudioConfigurationChanged -= OnAudioConfigurationChanged;

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        private void TakeOver(AudioManager other)
        {
            if (!Mathf.Approximately(other.volume, 1f)) volume = other.volume;
            foreach (var voice in other.voices)
            {
                if (!voice.source) continue;
                if (voice.channel == other.defaultChannel) voice.channel = defaultChannel;
                voice.source.transform.SetParent(transform, true);
                voices.Add(voice);
            }
            foreach (var source in other.pool)
            {
                if (!source) continue;
                source.transform.SetParent(transform, false);
                pool.Add(source);
            }
            foreach (var pair in other.lastPlayTimes) lastPlayTimes[pair.Key] = pair.Value;

            other.voices.Clear();
            other.pool.Clear();
            Destroy(other.gameObject);
        }

        /// <summary>
        /// Unity stops every source when the audio device changes, e.g. as headphones are plugged in. Loops go on.
        /// </summary>
        private void OnAudioConfigurationChanged(bool deviceWasChanged)
        {
            foreach (var voice in voices)
            {
                if (!voice.source || !voice.source.loop || voice.source.isPlaying) continue;
                voice.source.Play();
                if (voice.isHeld) voice.source.Pause();
            }
        }

        #endregion

        #region Voices

        private AudioHandle PlaySound(Sound sound, AudioChannel channel, bool hasPosition, Transform target, Vector3 position,
            bool loop, float pitch, float soundVolume, float delay)
        {
            if (sound == null) return AudioHandle.None;

            // Unscaled, so the cooldown also runs while the game is paused.
            var now = Time.unscaledTime;
            var hasCooldown = delay <= 0f && sound.cooldown > 0f;
            if (hasCooldown && lastPlayTimes.TryGetValue(sound, out var last) && now - last < sound.cooldown)
                return AudioHandle.None;

            var handle = StartVoice(sound.PickClip(), channel, hasPosition, target, position, loop, sound.PickPitch() * pitch,
                sound.volume * soundVolume, delay);
            if (hasCooldown && handle.IsValid)
            {
                if (lastPlayTimes.Count >= COOLDOWNS_BEFORE_CLEANUP) RemoveExpiredCooldowns(now);
                lastPlayTimes[sound] = now;
            }
            return handle;
        }

        // Sounds of destroyed objects would stay in the dictionary for good.
        private void RemoveExpiredCooldowns(float now)
        {
            expiredCooldowns.Clear();
            foreach (var pair in lastPlayTimes)
                if (now - pair.Value >= pair.Key.cooldown) expiredCooldowns.Add(pair.Key);
            foreach (var sound in expiredCooldowns) lastPlayTimes.Remove(sound);
            expiredCooldowns.Clear();
        }

        private AudioHandle StartVoice(AudioClip clip, AudioChannel channel, bool hasPosition, Transform target,
            Vector3 position, bool loop, float pitch, float voiceVolume, float delay)
        {
            if (!clip) return AudioHandle.None;

            channel ??= defaultChannel;
            if (!channel.ignoreVoiceLimit && CountLimitedVoices() >= maxVoices) return AudioHandle.None;

            var source = GetFreeSource();
            var voice = new Voice
            {
                id = nextId,
                source = source,
                channel = channel,
                volume = voiceVolume,
                pitch = pitch,
                hasPosition = hasPosition,
                follows = target,
                target = target,
                offset = position,
                delayLeft = Mathf.Max(0f, delay),
                clipLeft = clip.length,
            };
            nextId = nextId == int.MaxValue ? 1 : nextId + 1;

            source.clip = clip;
            source.loop = loop;
            source.dopplerLevel = 0f;
            source.panStereo = 0f;
            source.spatialBlend = hasPosition && channel.placement == SoundPlacement.World3D ? 1f : 0f;
            SetRolloff(voice);
            source.transform.position = target ? target.TransformPoint(position) : position;
            if (hasPosition && channel.placement == SoundPlacement.ScreenPan)
                source.panStereo = GetScreenPan(source.transform.position);
            UpdateSource(voice);

            source.gameObject.SetActive(true);
            if (delay > 0f) source.PlayDelayed(delay);
            else source.Play();
            voices.Add(voice);
            UpdateHold(voice);
            return new AudioHandle(voice.id);
        }

        private int CountLimitedVoices()
        {
            var count = 0;
            foreach (var voice in voices)
                if (!voice.channel.ignoreVoiceLimit) count++;
            return count;
        }

        private AudioSource CreateSource()
        {
            var go = new GameObject("Audio Source");
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            go.SetActive(false);
            return source;
        }

        private AudioSource GetFreeSource()
        {
            while (pool.Count > 0)
            {
                var source = pool[pool.Count - 1];
                pool.RemoveAt(pool.Count - 1);
                if (source) return source;
            }
            return CreateSource();
        }

        private static Voice FindVoice(AudioHandle handle)
        {
            if (!instance || !handle.IsValid) return null;
            foreach (var voice in instance.voices)
                if (voice.id == handle.id) return voice;
            return null;
        }

        private void StopVoice(Voice voice, float fadeOut)
        {
            if (fadeOut <= 0f || voice.isHeld || !voice.source || !voice.source.isPlaying)
            {
                Release(voice);
                return;
            }
            if (voice.isFadingOut) return;

            voice.isFadingOut = true;
            voice.fadeStartTime = Time.unscaledTime;
            voice.fadeDuration = fadeOut;
        }

        private void Release(Voice voice)
        {
            voices.Remove(voice);
            if (!voice.source) return;

            voice.source.Stop();
            voice.source.clip = null;
            voice.source.gameObject.SetActive(false);
            pool.Add(voice.source);
        }

        // After the things that sounds follow have moved.
        private void LateUpdate()
        {
            for (var i = voices.Count - 1; i >= 0; i--)
            {
                var voice = voices[i];
                // Its source, or what it followed, was destroyed.
                if (!voice.source || (voice.follows && !voice.target))
                {
                    Release(voice);
                    continue;
                }
                if (voice.isFadingOut && Time.unscaledTime - voice.fadeStartTime >= voice.fadeDuration)
                {
                    Release(voice);
                    continue;
                }

                if (voice.follows)
                {
                    var position = voice.target.TransformPoint(voice.offset);
                    voice.source.transform.position = position;
                    if (voice.channel.placement == SoundPlacement.ScreenPan) voice.source.panStereo = GetScreenPan(position);
                }

                UpdateHold(voice);
                UpdateSource(voice);
                if (IsOver(voice)) Release(voice);
            }
        }

        /// <summary>
        /// Whether a voice played to its end. A loop only ends when it is stopped.
        /// </summary>
        private static bool IsOver(Voice voice)
        {
            if (voice.isHeld || voice.source.loop) return false;
            if (AudioListener.pause && voice.channel.pause != AudioPauseMode.Never) return false;

            if (voice.delayLeft > 0f)
            {
                voice.delayLeft -= Time.unscaledDeltaTime;
                return false;
            }
            voice.clipLeft -= Time.unscaledDeltaTime * voice.source.pitch;
            if (voice.source.isPlaying) return false;

            // Audio can stop for a moment while the game isn't focused, which isn't the sound being over.
            return Application.isFocused || voice.clipLeft < -1f;
        }

        private static void UpdateHold(Voice voice)
        {
            var isHeld = voice.channel.pause == AudioPauseMode.WithTimeScale && Time.timeScale <= 0f;
            if (isHeld == voice.isHeld) return;

            voice.isHeld = isHeld;
            if (isHeld) voice.source.Pause();
            else voice.source.UnPause();
        }

        /// <summary>
        /// Puts the current volumes, pitch and mixer group on a voice's source.
        /// </summary>
        private void UpdateSource(Voice voice)
        {
            var source = voice.source;
            var channel = voice.channel;

            var level = voice.volume * voice.volumeScale * volume * channel.volume;
            if (voice.hasPosition && channel.gainAt != null)
                level *= Mathf.Clamp01(channel.gainAt(source.transform.position));
            if (voice.isFadingOut)
                level *= 1f - Mathf.Clamp01((Time.unscaledTime - voice.fadeStartTime) / voice.fadeDuration);

            source.volume = level;
            source.pitch = Mathf.Max(MIN_PITCH, voice.pitch * channel.pitch);
            source.outputAudioMixerGroup = channel.mixerGroup;
            source.ignoreListenerPause = channel.pause == AudioPauseMode.Never;
            if (voice.hasFlatRolloff != (channel.gainAt != null)) SetRolloff(voice);
        }

        private static void SetRolloff(Voice voice)
        {
            var source = voice.source;
            var channel = voice.channel;
            source.minDistance = channel.minDistance;
            source.maxDistance = channel.maxDistance;

            voice.hasFlatRolloff = channel.gainAt != null;
            if (voice.hasFlatRolloff)
            {
                flatRolloff ??= AnimationCurve.Constant(0f, 1f, 1f);
                source.rolloffMode = AudioRolloffMode.Custom;
                source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, flatRolloff);
            }
            else source.rolloffMode = AudioRolloffMode.Logarithmic;
        }

        private float GetScreenPan(Vector3 position)
        {
            var cam = Camera.main;
            if (!cam || screenPanAmount <= 0f) return 0f;

            var point = cam.WorldToViewportPoint(position);
            var side = (point.x - .5f) * 2f;
            // A perspective camera mirrors what is behind it.
            if (point.z < 0f && !cam.orthographic) side = -side;
            return Mathf.Clamp(side, -1f, 1f) * screenPanAmount;
        }

        #endregion
    }
}
