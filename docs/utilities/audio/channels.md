# Channels

An <xref:Espale.Utilities.Audio.AudioChannel> holds what a kind of sound shares, such as the UI's, the effects' or the ambience's. Make one for each kind and pass it when you play a sound:

```csharp
AudioManager.Play(clickSound, uiChannel);
AudioManager.PlayAt(explosionSound, position, effectsChannel);
```

| Field | Description |
| --- | --- |
| `mixerGroup` | Optional `AudioMixerGroup` the sounds play through. |
| `volume` | How loud the channel is, on top of each sound's own volume. |
| `pause` | What pauses the sounds, see [Pausing](#pausing). |
| `placement` | How sounds with a position play, see [Placement](#placement). |
| `minDistance`, `maxDistance` | The falloff distances of 3D sounds. |
| `ignoreVoiceLimit` | The sounds always play, see [Loops in the background](#loops-in-the-background). |
| `pitch` | Set from code. Pitch on top of each sound's own. |
| `gainAt` | Set from code. How loud a sound is at a position, see [Volume by position](#volume-by-position). |

Changes to a channel reach the sounds that are already playing. The exception is `placement`, which is best left as it is while the channel's sounds play.

## Where to keep them

A channel is told apart by its instance, and Unity makes a copy for every component that has one as a field. Keep each channel in one place and read it from there:

```csharp
[CreateAssetMenu(menuName = "Game/Audio Channels")]
public class AudioChannels : ScriptableObject
{
    public AudioChannel ui = new() { pause = AudioPauseMode.Never };
    public AudioChannel effects = new() { pause = AudioPauseMode.WithTimeScale };
}
```

## Pausing

| `AudioPauseMode` | The sounds pause while |
| --- | --- |
| `WithListener` (default) | `AudioListener.pause` is on. |
| `WithTimeScale` | `AudioListener.pause` is on or `Time.timeScale` is 0. |
| `Never` | Never. Use it for a pause menu's own sounds. |

## Placement

| `SoundPlacement` | A sound with a position plays |
| --- | --- |
| `ScreenPan` (default) | Panned left or right by where it shows on the screen of `Camera.main`. The distance to the camera changes nothing. Made for 2D games. |
| `World3D` | In 3D, from its position to the `AudioListener`. It plays at full volume up to `minDistance` and doesn't get any quieter past `maxDistance`. |

## Volume by position

Set `gainAt` to decide yourself how loud a sound is at a position, for example to turn sounds down as the camera zooms out or outside of the room the player is in. It returns a value between 0 and 1, applies to every sound of the channel that has a position, and replaces the distance falloff of `World3D`.

```csharp
effectsChannel.gainAt = position => currentRoom.Contains(position) ? 1f : .2f;
```

## Loops in the background

The manager plays a limited number of sounds at once, and skips new ones past it. Turn on `ignoreVoiceLimit` for the channel of long loops, such as wind or rain. They then always start, and don't take the place of short sounds.

Use it for a few loops only. Unity has a limit of its own, **Max Real Voices** in **Project Settings > Audio**, past which the quietest sounds can't be heard.
