# MusicPlayer

<xref:Espale.Utilities.Audio.MusicPlayer> plays one <xref:Espale.Utilities.Audio.MusicTrack> at a time and crossfades to the next. Add **Espale Studios > Audio > Music Player** to an object, and keep that object with `DontDestroyOnLoad` if the music should go on through scene loads.

```csharp
[SerializeField] private MusicPlayer music;
[SerializeField] private MusicTrack menuTrack;
[SerializeField] private MusicTrack battleTrack;

private void Start() => music.Play(menuTrack, fade: 1f);
public void StartBattle() => music.Play(battleTrack, fade: 2f);
```

Playing the track that is already on lets it carry on, so you can call `Play` whenever a scene loads. Pass `restart: true` to start it over.

## Tracks

| Field | Description |
| --- | --- |
| `intro` | Optional, played once before the clip, which follows with no gap. It isn't faded in, so any fade in has to be part of the file. |
| `clip` | The music itself, which loops. |
| `volume` | How loud the track is, between 0 and 1. |

> [!TIP]
> MP3 files have a little silence at their ends, which you can hear as a gap in a loop. Use WAV or OGG files for music.

## Pausing, stopping and seeking

```csharp
music.Pause(fade: .5f);   // Remembers where the track was.
music.Resume(fade: .5f);  // Goes on from there.
music.Stop(fade: 1f);     // Forgets the track.
music.Seek(30f);          // Seconds into the track, counting its intro.
```

`Position` and `Duration` give what you need for a progress bar. Disabling the component also pauses the music until it is enabled again.

## Playlists

A track loops until something else plays. Set `Plays` to have it end after its clip played that many times. The `Ending` event is raised as the track starts to fade out, `EndFade` seconds before its end. Play the next track in it to crossfade:

```csharp
[SerializeField] private MusicPlayer music;
[SerializeField] private MusicTrack[] tracks;
private int index;

private void Start()
{
    music.Plays = 1;
    music.Ending += PlayNext;
    music.Play(tracks[0]);
}

private void OnDestroy()
{
    if (music) music.Ending -= PlayNext;
}

private void PlayNext(float fade)
{
    index = (index + 1) % tracks.Length;
    music.Play(tracks[index], fade);
}
```

## Muffling

`LowPassCutoff` muffles the music above a frequency, for example while a menu is open. `MusicPlayer.NO_LOW_PASS` turns the filter off. Change it over a few frames for a smooth transition.

```csharp
music.LowPassCutoff = isMenuOpen ? 800f : MusicPlayer.NO_LOW_PASS;
```

## Settings

| Setting | Default | Description |
| --- | --- | --- |
| **Channel** | | The mixer group, the volume and what pauses the music, see [Channels](channels.md). Nothing pauses it by default. The placement and pitch aren't used. |
| **Volume** | 1 | Scales every track's volume. |
| **Plays** | 0 | Times a track's clip plays before the track is over. 0 loops it. |
| **End Fade** | 2.5 | Seconds before the end of a track at which it starts to fade out. At most a quarter of its clip. |
| **Low Pass Cutoff** | 22000 | Muffles the music above this frequency in Hz. |
| **Low Pass Resonance** | 1 | The low-pass filter's resonance (Q). 1 is flat. |
