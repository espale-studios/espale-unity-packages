using System;
using System.Collections.Generic;
using UnityEngine;

namespace Espale.Utilities.Audio
{
    /// <summary>
    /// Plays one <see cref="MusicTrack"/> at a time and crossfades to the next. It loops a track with no gap after its
    /// intro, and can pause and seek. What plays when is up to you: call <see cref="Play"/>, and use
    /// <see cref="Ending"/> to go on to another track.
    /// </summary>
    /// <remarks>
    /// Put it on an object that is kept with <c>DontDestroyOnLoad</c> if the music should go on through scene loads.
    /// Fades don't depend on the time scale.
    /// </remarks>
    [AddComponentMenu("Espale Studios/Audio/Music Player")]
    public class MusicPlayer : MonoBehaviour
    {
        /// <summary>The value of <see cref="LowPassCutoff"/> that leaves the music as it is.</summary>
        public const float NO_LOW_PASS = 22000f;

        private const int MAX_DECKS = 3;
        // Sources are scheduled this many seconds ahead, so the intro and the clip line up exactly.
        private const double LEAD = .1;
        // Hides the click of a source that starts or stops in the middle of a clip.
        private const float SHORT_FADE = .1f;

        [Tooltip("The mixer group, the volume and what pauses the music. Its placement isn't used.")]
        [SerializeField] private AudioChannel channel = new() { pause = AudioPauseMode.Never };
        [Tooltip("Scales every track's volume.")]
        [SerializeField, Range(0f, 1f)] private float volume = 1f;
        [Tooltip("Times a track's clip plays before the track is over. 0 loops it until something else plays.")]
        [SerializeField, Min(0)] private int plays;
        [Tooltip("Seconds before the end of a track at which it starts to fade out. At most a quarter of its clip.")]
        [SerializeField, Min(0f)] private float endFade = 2.5f;
        [Tooltip("Muffles the music above this frequency (Hz). 22000 leaves it as it is.")]
        [SerializeField, Range(10f, NO_LOW_PASS)] private float lowPassCutoff = NO_LOW_PASS;
        [Tooltip("The low-pass filter's resonance (Q). 1 is flat.")]
        [SerializeField, Range(1f, 10f)] private float lowPassResonance = 1f;

        private readonly List<Deck> decks = new();
        private Deck current;
        // The track to go on with once nothing holds the music, e.g. a pause.
        private MusicTrack heldTrack;
        private double heldPosition;
        private bool heldWithIntro;
        private bool isPaused;
        // The DSP clock stands still while the listener is paused. This is how far music that ignores that pause got ahead.
        private double clockOffset;
        private bool wasClockFrozen;

        /// <summary>Two sources, so a clip can be scheduled to start as its intro ends.</summary>
        private class Deck
        {
            public AudioSource intro;
            public AudioSource loop;
            public AudioLowPassFilter introFilter;
            public AudioLowPassFilter loopFilter;

            public MusicTrack track;
            // The clips it plays, as the track can be changed while it does.
            public AudioClip clip;
            public double introLength;
            public double clipLength;
            // Clock time of the track's position 0.
            public double start;
            // Clock time and position its sources were started for, a moment ahead.
            public double startsAt;
            public double startPosition;
            // Position from which the track is over.
            public double end;
            // Position it got to by the last update.
            public double position;
            // The clip is scheduled and hasn't started.
            public bool isLoopPending;
            public float level;
            public float fadeTo;
            public float fadeSpeed;

            public bool HasIntro => introLength > 0;
            public double RunLength(int plays) => introLength + clipLength * Math.Max(1, plays);

            public void Stop()
            {
                intro.Stop();
                loop.Stop();
                intro.clip = null;
                loop.clip = null;
                track = null;
                clip = null;
                isLoopPending = false;
                level = fadeTo = 0f;
            }
        }

        #region API

        /// <summary>
        /// Raised when the current track starts to fade out because it played <see cref="Plays"/> times. Play the next one
        /// in it to crossfade. The parameter is the fade's length in seconds. If nothing is played, the track fades out.
        /// </summary>
        public event Action<float> Ending;

        /// <summary>The track that is playing or paused, <c>null</c> if there is none.</summary>
        public MusicTrack Current => current != null ? current.track : heldTrack;

        /// <summary>Whether a track is on and not paused.</summary>
        public bool IsPlaying => current != null && !IsHeld;

        /// <summary>Whether <see cref="Pause"/> paused the music.</summary>
        public bool IsPaused => isPaused;

        /// <summary>
        /// The mixer group, the volume and what pauses the music. Its placement and pitch aren't used.
        /// </summary>
        public AudioChannel Channel
        {
            get => channel;
            set => channel = value ?? new AudioChannel { pause = AudioPauseMode.Never };
        }

        /// <summary>Scales every track's volume, between 0 and 1.</summary>
        public float Volume
        {
            get => volume;
            set => volume = Mathf.Clamp01(value);
        }

        /// <summary>
        /// Times a track's clip plays before the track is over. 0 loops it until something else plays. A change also applies
        /// to the current track, which always finishes the run of its clip that it is in.
        /// </summary>
        public int Plays
        {
            get => plays;
            set
            {
                plays = Mathf.Max(0, value);
                if (current != null) SetEnd(current);
            }
        }

        /// <summary>
        /// Seconds before the end of a track at which <see cref="Ending"/> is raised. At most a quarter of the track's clip.
        /// </summary>
        public float EndFade
        {
            get => endFade;
            set => endFade = Mathf.Max(0f, value);
        }

        /// <summary>Muffles the music above this frequency in Hz. <see cref="NO_LOW_PASS"/> turns the filter off.</summary>
        public float LowPassCutoff
        {
            get => lowPassCutoff;
            set => lowPassCutoff = Mathf.Clamp(value, 10f, NO_LOW_PASS);
        }

        /// <summary>The low-pass filter's resonance (Q), between 1 and 10. 1 is flat.</summary>
        public float LowPassResonance
        {
            get => lowPassResonance;
            set => lowPassResonance = Mathf.Clamp(value, 1f, 10f);
        }

        /// <summary>
        /// Seconds the current track takes: its intro if it played, and its clip <see cref="Plays"/> times. A looping track
        /// counts its clip once.
        /// </summary>
        public float Duration
        {
            get
            {
                if (current != null) return (float) current.RunLength(plays);
                if (heldTrack == null) return 0f;
                return (float) ((heldWithIntro ? GetLength(heldTrack.intro) : 0) +
                                GetLength(heldTrack.clip) * Math.Max(1, plays));
            }
        }

        /// <summary>
        /// Seconds into the current track, up to <see cref="Duration"/>. A looping track goes back to the start of its clip.
        /// </summary>
        public float Position
        {
            get
            {
                var position = current != null ? GetPosition(current) : heldPosition;
                var duration = Duration;
                if (position <= duration || duration <= 0f) return (float) position;

                var clipLength = current != null ? current.clipLength : GetLength(heldTrack.clip);
                return (float) (duration - clipLength + (position - duration) % clipLength);
            }
        }

        /// <summary>
        /// Crossfades to a track. If it is already playing, it carries on, unless it is ending or
        /// <paramref name="restart"/> is set. This also ends a <see cref="Pause"/>.
        /// </summary>
        /// <param name="track">The track to play. <c>null</c>, or one with no clip, fades the music out.</param>
        /// <param name="fade">Seconds the crossfade takes. An intro played from its start isn't faded in.</param>
        /// <param name="withIntro">Whether the track's intro plays. Without it the clip fades in.</param>
        /// <param name="position">Seconds into the track to start at, counting the intro if it plays.</param>
        /// <param name="restart">Whether the track starts over if it is already playing.</param>
        public void Play(MusicTrack track, float fade = 0f, bool withIntro = true, float position = 0f, bool restart = false)
        {
            if (track == null || !track.clip)
            {
                Stop(fade);
                return;
            }

            isPaused = false;
            var isSame = current != null ? current.clip == track.clip : heldTrack != null && heldTrack.clip == track.clip;
            if (isSame && !restart)
            {
                // The volume can differ, e.g. when two lists have the same clip.
                if (current != null) current.track = track;
                else
                {
                    heldTrack = track;
                    heldWithIntro &= track.intro;
                }
                return;
            }

            Begin(track, Math.Max(0f, position), withIntro && track.intro, fade);
        }

        /// <summary>
        /// Fades the music out and forgets the track.
        /// </summary>
        /// <param name="fade">Seconds the fade takes.</param>
        public void Stop(float fade = 0f)
        {
            FadeOutAll(fade);
            heldTrack = null;
            isPaused = false;
        }

        /// <summary>
        /// Fades the music out and remembers where the track was, for <see cref="Resume"/>.
        /// </summary>
        /// <param name="fade">Seconds the fade takes.</param>
        public void Pause(float fade = SHORT_FADE)
        {
            if (Current == null) return;
            isPaused = true;
            Hold(fade);
        }

        /// <summary>
        /// Goes on with the track from where <see cref="Pause"/> left it.
        /// </summary>
        /// <param name="fade">Seconds the track takes to fade in.</param>
        public void Resume(float fade = SHORT_FADE)
        {
            if (!isPaused) return;
            isPaused = false;
            if (heldTrack != null && !IsHeld) Begin(heldTrack, heldPosition, heldWithIntro, fade);
        }

        /// <summary>
        /// Moves the current track to another position. A paused track stays paused.
        /// </summary>
        /// <param name="position">Seconds into the track, between 0 and <see cref="Duration"/>.</param>
        /// <param name="fade">Seconds the crossfade to the new position takes.</param>
        public void Seek(float position, float fade = SHORT_FADE)
        {
            var track = Current;
            if (track == null) return;

            // Just short of the end, where the track would be over already.
            position = Mathf.Clamp(position, 0f, Mathf.Max(0f, Duration - SHORT_FADE));
            Begin(track, position, current != null ? current.HasIntro : heldWithIntro, fade);
        }

        #endregion

        private bool IsHeld => isPaused || !isActiveAndEnabled ||
                               (channel.pause == AudioPauseMode.WithTimeScale && Time.timeScale <= 0f);

        /// <summary>Whether the DSP clock stands still while the music plays on.</summary>
        private bool IsClockFrozen => AudioListener.pause && channel.pause == AudioPauseMode.Never;

        private double Clock => AudioSettings.dspTime + clockOffset;

        private static double GetLength(AudioClip clip) => clip ? (double) clip.samples / clip.frequency : 0;

        private double GetPosition(Deck deck) => Math.Max(0, Clock - deck.start);

        private void OnEnable() => AudioSettings.OnAudioConfigurationChanged += OnAudioConfigurationChanged;

        private void OnDisable()
        {
            AudioSettings.OnAudioConfigurationChanged -= OnAudioConfigurationChanged;
            // Goes on when it is enabled again.
            Hold(0f);
        }

        /// <summary>
        /// Unity stops every source when the audio device changes, e.g. as headphones are plugged in.
        /// </summary>
        private void OnAudioConfigurationChanged(bool deviceWasChanged)
        {
            var playing = current;
            var track = playing?.track;
            // The clock may have started over, so not from it.
            var position = playing?.position ?? 0;
            var withIntro = playing != null && playing.HasIntro;

            foreach (var deck in decks) deck.Stop();
            current = null;
            if (track != null) Begin(track, position, withIntro, 0f);
        }

        /// <summary>Stops the music for as long as something holds it, and remembers where it was.</summary>
        private void Hold(float fade)
        {
            if (current != null)
            {
                heldTrack = current.track;
                heldPosition = GetPosition(current);
                heldWithIntro = current.HasIntro;
            }
            FadeOutAll(fade);
        }

        /// <summary>Starts a track, or has it start once nothing holds the music.</summary>
        private void Begin(MusicTrack track, double position, bool withIntro, float fade)
        {
            FadeOutAll(fade);
            if (IsHeld)
            {
                heldTrack = track;
                heldPosition = position;
                heldWithIntro = withIntro;
                return;
            }

            heldTrack = null;
            // Its clip was taken out while it was held.
            if (!track.clip) return;

            var deck = GetFreeDeck();
            deck.track = track;
            deck.clip = track.clip;
            deck.introLength = withIntro ? GetLength(track.intro) : 0;
            deck.clipLength = GetLength(track.clip);
            deck.position = position;
            StartSources(deck, position);
            SetEnd(deck);

            // An intro heard from its start fades in by itself.
            FadeTo(deck, 1f, deck.HasIntro && position <= 0 ? 0f : fade);
            current = deck;
            UpdateSources(deck);
        }

        private void StartSources(Deck deck, double position)
        {
            var time = Clock + (IsClockFrozen ? 0 : LEAD);
            deck.start = time - position;
            deck.startsAt = time;
            deck.startPosition = position;
            deck.isLoopPending = false;
            deck.intro.ignoreListenerPause = deck.loop.ignoreListenerPause = channel.pause == AudioPauseMode.Never;

            if (position < deck.introLength)
            {
                StartSource(deck.intro, deck.track.intro, position, time);
                SetClip(deck.loop, deck.clip, 0);
                deck.isLoopPending = true;
                // Otherwise it's started by hand, see UpdateClock.
                if (!IsClockFrozen) deck.loop.PlayScheduled(deck.start + deck.introLength - clockOffset);
            }
            else StartSource(deck.loop, deck.clip, (position - deck.introLength) % deck.clipLength, time);
        }

        private void StartSource(AudioSource source, AudioClip clip, double position, double time)
        {
            SetClip(source, clip, position);
            // Nothing can be scheduled on a clock that stands still.
            if (IsClockFrozen) source.Play();
            else source.PlayScheduled(time - clockOffset);
        }

        private static void SetClip(AudioSource source, AudioClip clip, double position)
        {
            source.clip = clip;
            source.timeSamples = Mathf.Clamp((int) (position * clip.frequency), 0, clip.samples - 1);
        }

        /// <summary>Works out at which position a track is over, after the run of the clip that it is in.</summary>
        private void SetEnd(Deck deck)
        {
            if (plays <= 0)
            {
                deck.end = double.PositiveInfinity;
                return;
            }

            deck.end = deck.RunLength(plays);
            var position = Math.Max(deck.position, GetPosition(deck));
            if (position >= deck.end)
                deck.end += (Math.Floor((position - deck.end) / deck.clipLength) + 1) * deck.clipLength;
        }

        private void LateUpdate()
        {
            UpdateClock();

            if (IsHeld)
            {
                if (current != null) Hold(SHORT_FADE);
            }
            else if (current == null && heldTrack != null) Begin(heldTrack, heldPosition, heldWithIntro, SHORT_FADE);

            if (current != null) UpdateEnding();

            foreach (var deck in decks)
            {
                if (!deck.clip) continue;
                deck.position = GetPosition(deck);
                deck.level = Mathf.MoveTowards(deck.level, deck.fadeTo, deck.fadeSpeed * Time.unscaledDeltaTime);
                if (deck.level <= 0f && deck.fadeTo <= 0f) deck.Stop();
                else UpdateSources(deck);
            }
        }

        private void UpdateClock()
        {
            var isFrozen = IsClockFrozen;
            if (isFrozen && wasClockFrozen) clockOffset += Time.unscaledDeltaTime;

            foreach (var deck in decks)
            {
                // Scheduled right before the clock stopped, so it wouldn't start.
                if (deck.clip && isFrozen && !wasClockFrozen && Clock < deck.startsAt)
                    StartSources(deck, deck.startPosition);
                if (!deck.isLoopPending) continue;
                var joinTime = deck.start + deck.introLength;
                if (Clock >= joinTime)
                {
                    deck.isLoopPending = false;
                    if (!isFrozen) continue;
                    // Not exact, but the schedule waits for the clock.
                    deck.loop.Stop();
                    deck.loop.timeSamples = 0;
                    deck.loop.Play();
                }
                else if (wasClockFrozen && !isFrozen)
                {
                    // The intro went on while the clock stood still, so the clip has to start earlier than scheduled.
                    deck.loop.Stop();
                    deck.loop.PlayScheduled(joinTime - clockOffset);
                }
            }
            wasClockFrozen = isFrozen;
        }

        private void UpdateEnding()
        {
            // At most a quarter of the clip, so a short one doesn't fade as soon as it starts. Never quite 0, so the clip
            // isn't heard starting over.
            var fade = Mathf.Max(SHORT_FADE * .5f, Mathf.Min(endFade, (float) current.clipLength * .25f));
            if (GetPosition(current) < current.end - fade) return;

            var ended = current;
            FadeTo(ended, 0f, fade);
            // Before the event, so playing the same track again in it starts it over.
            current = null;
            Ending?.Invoke(fade);
        }

        private void UpdateSources(Deck deck)
        {
            var level = deck.track.volume * volume * channel.volume * deck.level;
            var hasFilter = lowPassCutoff < NO_LOW_PASS;
            UpdateSource(deck.intro, deck.introFilter, level, hasFilter);
            UpdateSource(deck.loop, deck.loopFilter, level, hasFilter);
        }

        private void UpdateSource(AudioSource source, AudioLowPassFilter filter, float level, bool hasFilter)
        {
            source.volume = level;
            source.outputAudioMixerGroup = channel.mixerGroup;
            source.ignoreListenerPause = channel.pause == AudioPauseMode.Never;
            filter.enabled = hasFilter;
            if (!hasFilter) return;
            filter.cutoffFrequency = lowPassCutoff;
            filter.lowpassResonanceQ = lowPassResonance;
        }

        private void FadeOutAll(float fade)
        {
            foreach (var deck in decks)
            {
                if (!deck.clip) continue;
                if (fade <= 0f) deck.Stop();
                else FadeTo(deck, 0f, fade);
            }
            current = null;
        }

        private static void FadeTo(Deck deck, float level, float duration)
        {
            deck.fadeTo = level;
            if (duration <= 0f) deck.level = level;
            else deck.fadeSpeed = Mathf.Abs(level - deck.level) / duration;
        }

        private Deck GetFreeDeck()
        {
            foreach (var deck in decks)
                if (!deck.clip) return deck;

            if (decks.Count < MAX_DECKS)
            {
                var deck = new Deck();
                (deck.intro, deck.introFilter) = CreateSource("Music Intro", false);
                (deck.loop, deck.loopFilter) = CreateSource("Music Loop", true);
                decks.Add(deck);
                return deck;
            }

            // All of them still fade out, so the quietest one is cut.
            var quietest = decks[0];
            foreach (var deck in decks)
                if (deck.level < quietest.level) quietest = deck;
            quietest.Stop();
            return quietest;
        }

        private (AudioSource, AudioLowPassFilter) CreateSource(string sourceName, bool loop)
        {
            var go = new GameObject(sourceName);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
            // The last to be cut when Unity runs out of real voices.
            source.priority = 0;
            var filter = go.AddComponent<AudioLowPassFilter>();
            filter.enabled = false;
            return (source, filter);
        }
    }
}
