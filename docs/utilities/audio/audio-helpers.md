# AudioHelpers

Volume to decibel conversion and random clip picking, in the `Espale.Utilities.Audio` namespace.

> [!NOTE]
> Before version 1.3.0 this class was `Espale.Utilities.AudioUtilities`. The old name still works, with a warning. To update a file, add `using Espale.Utilities.Audio;` and replace `AudioUtilities` with `AudioHelpers`.

```csharp
// Convert a linear volume in [0, 1] to decibels for an AudioMixer. Very small values return -80 dB.
mixer.SetFloat("MasterVolume", AudioHelpers.FloatToDecibel(volumeSlider.value));

// And back.
float linear = AudioHelpers.DecibelToFloat(-6f);
```

<xref:Espale.Utilities.Audio.AudioHelpers> also defines two serializable structs you can use as inspector fields:

- `AudioHelpers.AudioData`: a clip and a volume.
- `AudioHelpers.RandomAudioData`: several clip options and a volume. `AudioHelpers.ChooseRandomAudioData(randomData)` turns it into an `AudioData` with a random clip.

```csharp
public AudioHelpers.RandomAudioData footsteps;

void PlayFootstep()
{
    var data = AudioHelpers.ChooseRandomAudioData(footsteps);
    source.PlayOneShot(data.clip, data.volume);
}
```

For sounds with random pitch and cooldowns, use a [Sound](sounds.md) instead.
