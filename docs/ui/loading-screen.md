# LoadingScreen

<xref:Espale.UI.LoadingScreen> loads scenes behind a fade. No scene needs any setup, it creates itself the first time you use it.

```csharp
using Espale.UI;

LoadingScreen.Load("Level 1");  // by name
LoadingScreen.Load(2);          // by build index
```

The screen fades in, the scene loads, and the screen fades out once the new scene is ready. Clicks are blocked the whole time, and a second `Load` is ignored until the first one ends. It uses unscaled time, so it also works while the game is paused.

`LoadingScreen.IsLoading` tells whether a scene is being loaded.

## Changing how it looks

1. Create a prefab variant of `Espale Loading Screen`, which is in the package's `Runtime/Resources` folder.
2. Name it `Custom Loading Screen` and put it in any `Resources` folder of your project.

It's now used instead of the default one.

| Field | Description |
| --- | --- |
| **Spinner** | Optional, turns while the screen is visible. |
| **Fade Duration** | Duration of each fade, in seconds. |
| **Spin Speed** | Degrees per second. |
| **Settle Frames** | Frames to wait after the scene opens, so that its slow first frames stay hidden. |

## Fading the music

`OnFadeChange` is invoked with the visibility of the screen, from 0 (hidden) to 1 (covers everything):

```csharp
private void OnEnable() => LoadingScreen.OnFadeChange += FadeMusic;
private void OnDisable() => LoadingScreen.OnFadeChange -= FadeMusic;

private void FadeMusic(float visibility) => musicSource.volume = 1f - visibility;
```
