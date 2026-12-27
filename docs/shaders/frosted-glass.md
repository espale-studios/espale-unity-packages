# Frosted glass

**Shader:** `Espale/UI/Frosted Glass`

Makes UI panels look like frosted glass: the game behind the panel shows through blurred and tinted. The picture is blurred once per frame and shared, so ten panels need no more blurring than one.

It works with the 2D Renderer and the Universal Renderer, and needs no renderer feature.

> [!NOTE]
> The scripts need Unity 2022.3. In Unity 6 they are left out, and the shader draws flat tinted panels.

## Setting up a panel

1. Create a material and set its shader to **Espale > UI > Frosted Glass**.
2. Assign it to the **Material** field of an `Image`. The image's sprite only gives the panel its shape, for example rounded corners.
3. Add a <xref:Espale.Shaders.FrostedGlass> component to the same object. It keeps the blur running while the panel is enabled. When no panel is enabled, the blur stops and costs nothing.

The blur only runs in play mode. In edit mode the panel is drawn as flat tinted glass.

## Canvas types

Use a **Screen Space - Overlay** canvas. Overlay UI is drawn after the blur is made, so the glass shows the game and never itself. The glass doesn't show other overlay UI behind it.

Camera and world space canvases are part of the picture that gets blurred. Glass on them shows the previous frame, including the panel itself.

## Material properties

| Property | Reference | Default | Range | Description |
| --- | --- | --- | --- | --- |
| Tint | `_TintColor` | light blue | | Multiplies what is behind the glass. |
| Tint Strength | `_TintStrength` | `0.5` | 0 to 1 | How much of the tint is applied. |
| Fog Color | `_FogColor` | white | | A flat color mixed over the background. |
| Fog Amount | `_Fog` | `0.1` | 0 to 1 | How much fog is mixed in. Raise it to make text easier to read. |
| Background Saturation | `_Saturation` | `1.1` | 0 to 2 | `0` is black and white. |
| Frost Scatter | `_Frost` | `3` | 0 to 12 | Fine noise in the blur, like rough glass. |
| Grain | `_Grain` | `0.015` | 0 to 0.1 | Fine noise in the brightness. |
| Sheen Color | `_SheenColor` | white | | Color of the light from above. |
| Sheen From Above | `_Sheen` | `0.04` | 0 to 0.5 | Strength of that light. |
| Follow Graphic Alpha | `_UseGraphicAlpha` | on | | Fades the glass with the image's alpha and with a `CanvasGroup`. |

## Blur settings

All panels share one blur. To change it in the inspector, add a <xref:Espale.Shaders.BackgroundBlurSettings> component to an object in the scene, such as the canvas. To change it from code, use <xref:Espale.Shaders.BackgroundBlur>:

```csharp
using Espale.Shaders;

BackgroundBlur.Iterations = 5;               // 1 to 6, more is blurrier
BackgroundBlur.Spread = 1.2f;                // 0.5 to 3
BackgroundBlur.IncludePostProcessing = true; // show bloom, vignette and color grading
```

## Tips

- While a panel fades, everything under it shows through. Don't put a bright filled shape under the glass to make a border; draw the border as a ring on top.
- Only base cameras that draw to the screen are blurred. What overlay cameras in a camera stack draw isn't in the glass.
