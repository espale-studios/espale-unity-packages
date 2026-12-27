# Playing sounds

## Sound

<xref:Espale.Utilities.Audio.Sound> is a serializable class. Use it as a field in a component or a ScriptableObject:

| Field | Description |
| --- | --- |
| `clips` | One is picked at random each time the sound plays. Empty slots are skipped, and a sound with no clips plays nothing. |
| `volume` | How loud the sound is, between 0 and 1. |
| `pitchRange` | The lowest and highest pitch. One in between is picked at random each time. |
| `cooldown` | Seconds after playing in which the sound doesn't play again. Use it when many things can trigger the same sound at once. |

The cooldown belongs to the `Sound` instance and runs on unscaled time. Two components with a `Sound` field each have their own cooldown, even with the same clips. Keep the sound in one place, such as a ScriptableObject, to share it.

> [!TIP]
> If a sound you added to a list is silent, check that its volume and pitch range aren't 0.

## Playing a sound

<xref:Espale.Utilities.Audio.AudioManager>'s static methods can be called from anywhere:

```csharp
// No position, e.g. a button.
AudioManager.Play(clickSound);

// At a position in the world.
AudioManager.PlayAt(explosionSound, transform.position);

// Follows an object, and stops when the object is destroyed.
AudioManager.PlayOn(engineSound, car.transform, loop: true);

// A single clip, with no Sound.
AudioManager.PlayClip(clip, volume: .5f);
```

`Play`, `PlayAt` and `PlayOn` share these optional parameters:

| Parameter | Description |
| --- | --- |
| `channel` | How the sound plays, see [Channels](channels.md). |
| `loop` | Repeats the sound until it is stopped. |
| `pitch`, `volume` | Multiply the sound's own pitch and volume. |
| `delay` | Seconds until the sound starts. A delayed sound skips the cooldown, so you can queue a series. |

For example, a series of coins:

```csharp
// Three coins, each a little higher than the last.
for (var i = 0; i < 3; i++)
    AudioManager.Play(coinSound, delay: i * .08f, pitch: 1f + i * .1f);
```

## Stopping and fading

Each play method returns an <xref:Espale.Utilities.Audio.AudioHandle>. You can use a handle after its sound has ended, it just does nothing then.

```csharp
private AudioHandle engine;

private void OnEnable() => engine = AudioManager.PlayOn(engineSound, transform, loop: true);
private void Update() => engine.SetVolume(speed / maxSpeed);
private void OnDisable() => engine.Stop(fadeOut: .3f);
```

`AudioManager.StopAll()` stops every sound. Pass a channel to stop only that channel's sounds, for example when a level ends:

```csharp
AudioManager.StopAll(effectsChannel, fadeOut: .5f);
```

`StopAll` doesn't stop a [MusicPlayer](music-player.md).

## Settings

To change the defaults, add the **Espale Studios > Audio > Audio Manager** component to an object of its own in your first scene. The manager keeps that object through scene loads.

| Setting | Default | Description |
| --- | --- | --- |
| **Volume** | 1 | Scales every sound. Also available as `AudioManager.Volume`. |
| **Default Channel** | | The channel of sounds played without one. Also available as `AudioManager.DefaultChannel`. |
| **Initial Pool Size** | 12 | Audio sources made up front. More are made when they are all in use. |
| **Max Voices** | 32 | At most this many sounds play at once. A new one past it is skipped. |
| **Screen Pan Amount** | 0.4 | How far left or right a sound is panned at the screen's edges. 0 keeps it centered. |
