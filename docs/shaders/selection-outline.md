# Selection outline

<xref:Espale.Shaders.SelectionOutline> draws an outline around any set of renderers, for selected, hovered or highlighted objects. The renderers of one outline get a single line around their combined shape, and every object keeps its own materials.

It works on meshes, skinned meshes and sprites. It needs no renderer feature or scene setup, and costs nothing while nothing is outlined.

> [!NOTE]
> This needs Unity 2022.3. The scripts are left out in Unity 6.

## Usage

```csharp
using Espale.Shaders;
using UnityEngine;

public class Selectable : MonoBehaviour
{
    private OutlineHandle outline;

    public void Select() => outline ??= SelectionOutline.Add(gameObject, Color.yellow);

    public void Deselect()
    {
        outline?.Remove();
        outline = null;
    }

    private void OnDestroy() => Deselect();
}
```

`Add` takes a `GameObject`, which outlines every renderer under it, or your own list of renderers:

```csharp
var outline = SelectionOutline.Add(new Renderer[] { body, handle, lid });
```

Change the outline through the <xref:Espale.Shaders.OutlineHandle> it returns:

```csharp
outline.Color = Color.red;          // the alpha fades the outline
outline.Visible = false;            // hide it without removing it
outline.Dashed = true;              // a dashed line
outline.SetRenderers(newRenderers); // after the object's parts change
```

### Objects that change

`Add` copies the renderers once. If the parts of an object change while it's outlined, pass a method that fills a list instead. It's called every frame before drawing:

```csharp
outline = SelectionOutline.Add(list => root.GetComponentsInChildren(false, list), Color.white);
```

The list is empty when you get it. If you leave it empty, nothing is drawn, and the outline comes back once there is something in it. Remove the outline when the object is destroyed.

## Settings

These are shared by all outlines:

| Setting | Default | Description |
| --- | --- | --- |
| `SelectionOutline.Width` | `3` | Width in pixels on a 1080p screen, from 0.5 to 8. It scales with the resolution, up to 8 real pixels. |
| `SelectionOutline.AfterPostProcessing` | `true` | Keeps the exact color. Turn it off to let bloom and color grading change the outline. |
| `SelectionOutline.TargetCamera` | `null` | The camera that shows the outlines. `null` uses `Camera.main`. |
| `SelectionOutline.DashLength` | `9` | Length of the dashes of dashed outlines, in pixels on a 1080p screen. |
| `SelectionOutline.AlwaysDrawMask` | `false` | See [Drawing under the lines](#drawing-under-the-lines). |

## Make your own

### An overlay on the object

Set `Overlay` to draw the outlined object once more with a material of your own, for example to show that it can't be placed where it is. `OverlayAmount` fades it, from 0 (not drawn) to 1:

```csharp
outline.Overlay = scanlineMaterial;
outline.OverlayAmount = .5f;
```

The first pass of the material is drawn on every submesh, before post processing. Use `ZTest LEqual` to keep it to the visible surfaces, and read the amount in the shader:

```hlsl
Shader "Game/Scanline Overlay"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            ZTest LEqual
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float _EspaleOutlineOverlayAmount; // OutlineHandle.OverlayAmount
            float _EspaleOutlinePixelScale;    // Height of the picture / 1080

            float4 Vert(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS.xyz);
            }

            half4 Frag(float4 positionCS : SV_POSITION) : SV_Target
            {
                // Lines of 4 pixels at 1080p.
                half isLine = step(0.5, frac(positionCS.y / (8.0 * _EspaleOutlinePixelScale)));
                return half4(1, 0.5, 0, 0.5 * isLine * _EspaleOutlineOverlayAmount);
            }
            ENDHLSL
        }
    }
}
```

The overlay is only drawn while the outline is visible. The visible surfaces are found with the depth of the camera, so objects that don't write depth, such as sprites, don't hide it.

### Drawing under the lines

`SelectionOutline.BeforeOutlines` lets you queue your own render passes over the scene but under the lines. They can read the outline mask, for example to leave the outlined objects uncovered:

```csharp
private void OnEnable()
{
    SelectionOutline.BeforeOutlines += QueuePass;
    SelectionOutline.AlwaysDrawMask = true;
}

private void OnDisable()
{
    SelectionOutline.BeforeOutlines -= QueuePass;
    SelectionOutline.AlwaysDrawMask = false;
}

private void QueuePass(ScriptableRenderer renderer, RenderPassEvent passEvent)
{
    pass.renderPassEvent = passEvent;
    renderer.EnqueuePass(pass);
}
```

Without `AlwaysDrawMask`, nothing is drawn or raised while there is nothing to outline. Turn it on if your pass also has to draw then.

| Shader global | Description |
| --- | --- |
| `_EspaleOutlineMask` | A texture with one pixel for each pixel of the picture. The red channel is 0 where there is no outlined object. Otherwise it's the position of the object's outline in this frame + 1, over 255. |
| `_EspaleOutlineMaskSize` | The width and height of the mask, in `x` and `y`. |

Read the mask by pixel, with `LOAD_TEXTURE2D(_EspaleOutlineMask, int2(positionCS.xy)).r`. Only the color of the camera is bound when your pass starts, so bind the depth yourself if you need it.

## Good to know

- Outlines show through walls.
- When a small outlined object is in front of or behind a big one, both keep their own line.
- Up to 64 outlines are drawn at once. One outline can have any number of renderers.
- A renderer with `forceRenderingOff` is still outlined, so an invisible mesh can have an outline.
- Sprites are outlined along their picture. Pixels with less than half alpha count as empty.
- Shaders that move vertices, such as wind or squash effects, aren't followed. The outline uses the original mesh.
