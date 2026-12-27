# LoadingScreen

<xref:Espale.UI.LoadingScreen> loads scenes behind a fade. No scene needs any setup, it creates itself the first time you use it.

```csharp
using Espale.UI;

LoadingScreen.Load("Level 1");  // by name
LoadingScreen.Load(2);          // by build index
```

The screen fades in, the scene loads, and the screen fades out once the new scene is ready. Clicks are blocked the whole time, and a second `Load` is ignored until the first one ends. It uses unscaled time, so it also works while the game is paused.

`LoadingScreen.IsLoading` tells whether a scene is being loaded. A scene that isn't in the Build Settings logs an error, and nothing else happens.

## Doing something before the scene changes

Pass a method to call once the screen covers everything, while the old scene is still whole:

```csharp
LoadingScreen.Load("Main Menu", SaveGame);
```

If the method throws an exception, the exception is logged, the scene isn't loaded and the old scene is shown again. So a failed save doesn't cost the player their progress.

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

## Covering the start of the game

`CoverStart` keeps the first scene covered from its first frame until it's ready, then fades out. Call it before the scene loads:

```csharp
using Espale.UI;
using UnityEngine;

public static class GameStart
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Cover() => LoadingScreen.CoverStart();
}
```

A scene that isn't in the Build Settings, such as a test scene you play in the editor, isn't covered. `IsLoading` is `true` until the first scene is visible, and `Load` is ignored until then. Don't use it if your first scene only opens another one.

## Make your own

To change what the screen does and not only how it looks, make a subclass and override the steps you need. The rest of the flow stays the same.

| Step | When | Default |
| --- | --- | --- |
| `OnBegin` | In the same frame as `Load`. | Nothing |
| `Cover` | Covers the old scene. | Fades in |
| `LoadScene` | Everything is covered, and the callback of `Load` has run. | `SceneManager.LoadSceneAsync` |
| `WaitUntilReady` | The new scene is open, but still covered. | Waits for **Settle Frames** |
| `Uncover` | Shows the scene. Also used if the callback of `Load` failed. | Fades out |
| `OnEnd` | The scene is fully visible. | Nothing |

With `CoverStart`, the steps are `OnBegin`, `CoverInstantly`, `WaitUntilReady`, `UncoverStart` (the same as `Uncover` by default) and `OnEnd`. Override `ShouldCoverStart` to choose the scenes it covers.

This one slides a panel over the screen, and waits until the level says that it's ready:

```csharp
using System.Collections;
using Espale.UI;
using UnityEngine;

public class SlidingLoadingScreen : LoadingScreen
{
    [SerializeField] private RectTransform panel;
    [SerializeField] private float slideDuration = .5f;

    // A long frame counts as at most this much, so it can't swallow the animation.
    protected override float DeltaTime => Mathf.Min(base.DeltaTime, 1f / 30f);

    protected override IEnumerator Cover() => Slide(-1f, 0f);
    protected override IEnumerator Uncover() => Slide(0f, 1f);
    protected override void CoverInstantly() => SetPanel(0f);

    protected override IEnumerator WaitUntilReady()
    {
        while (!Level.IsReady) yield return null;
    }

    private IEnumerator Slide(float from, float to)
    {
        for (var t = 0f; t < 1f; t += DeltaTime / slideDuration)
        {
            SetPanel(Mathf.Lerp(from, to, t));
            yield return null;
        }
        SetPanel(to);
    }

    // 0 covers the screen, -1 and 1 are the screens next to it.
    private void SetPanel(float position)
    {
        panel.anchorMin = new Vector2(position, 0f);
        panel.anchorMax = new Vector2(position + 1f, 1f);
        InvokeFadeChange(1f - Mathf.Abs(position)); // For what listens to OnFadeChange.
    }
}
```

Put it on a prefab named `Custom Loading Screen` in a `Resources` folder, instead of the `LoadingScreen` component. Calls such as `LoadingScreen.Load` don't change.

- **Canvas**, **Canvas Group** and **Spinner** are optional. The canvas is turned on before `OnBegin` and off after `OnEnd`.
- If your transition doesn't fade, leave **Canvas Group** empty and make sure that the prefab has no `Canvas Group` with an alpha of 0. `SetVisibility` sets its alpha and also raises `OnFadeChange`.
- Call the base method when you override `Awake`, `Start`, `Update` or `OnDestroy`.
- Unity can't serialize two fields with the same name in a class and its base class. The names `canvas`, `canvasGroup`, `spinner`, `fadeDuration`, `spinSpeed` and `settleFrames` are taken.
- If your own `LoadScene` activates the scene itself, call [`UILayerManager.Clear`](ui-layers.md#changing-scenes) right before that to start with no open layers.

## Fading the music

`OnFadeChange` is invoked with the visibility of the screen, from 0 (hidden) to 1 (covers everything):

```csharp
private void OnEnable() => LoadingScreen.OnFadeChange += FadeMusic;
private void OnDisable() => LoadingScreen.OnFadeChange -= FadeMusic;

private void FadeMusic(float visibility) => musicSource.volume = 1f - visibility;
```
