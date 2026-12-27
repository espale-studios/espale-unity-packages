# Audio

The `Espale.Utilities.Audio` namespace plays sounds and music. Sounds get random clips and pitch, cooldowns, fades and stereo panning, and share a pool of audio sources. Music gets crossfades, gapless intros, pausing and seeking.

## Quick example

```csharp
using Espale.Utilities.Audio;
using UnityEngine;

public class Door : MonoBehaviour
{
    [SerializeField] private Sound openSound;

    public void Open() => AudioManager.PlayAt(openSound, transform.position);
}
```

Add a clip or two to **Open Sound** in the Inspector and call `Open()`. The <xref:Espale.Utilities.Audio.AudioManager> creates itself the first time you use it, so there is nothing to set up.

## What's inside

| Type | What it does |
| --- | --- |
| [Sound](sounds.md) | The data of a sound: its clips, volume, random pitch range and cooldown. |
| [AudioManager](sounds.md#playing-a-sound) | Plays sounds from a pool of audio sources. |
| [AudioHandle](sounds.md#stopping-and-fading) | Stops, fades out, pans or changes the volume of a sound that is playing. |
| [AudioChannel](channels.md) | The mixer group, volume, pausing and placement that a kind of sound shares. |
| [MusicPlayer](music-player.md) | Plays `MusicTrack`s with crossfades, intros and loops. |

It doesn't decide where you keep your sounds or which track plays when. `Sound`, `AudioChannel` and `MusicTrack` are plain serializable classes, so you can put them in components, prefabs or your own ScriptableObjects.

To turn a volume slider's value into decibels for an `AudioMixer`, see [AudioHelpers](audio-helpers.md).
