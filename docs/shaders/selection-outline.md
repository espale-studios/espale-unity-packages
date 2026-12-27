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
outline.SetRenderers(newRenderers); // after the object's parts change
```

## Settings

These are shared by all outlines:

| Setting | Default | Description |
| --- | --- | --- |
| `SelectionOutline.Width` | `3` | Width in pixels on a 1080p screen, from 0.5 to 8. It scales with the resolution, up to 8 real pixels. |
| `SelectionOutline.AfterPostProcessing` | `true` | Keeps the exact color. Turn it off to let bloom and color grading change the outline. |
| `SelectionOutline.TargetCamera` | `null` | The camera that shows the outlines. `null` uses `Camera.main`. |

## Good to know

- Outlines show through walls.
- When a small outlined object is in front of or behind a big one, both keep their own line.
- Up to 32 outlines are drawn at once. One outline can have any number of renderers.
- Sprites are outlined along their picture. Pixels with less than half alpha count as empty.
- Shaders that move vertices, such as wind or squash effects, aren't followed. The outline uses the original mesh.
