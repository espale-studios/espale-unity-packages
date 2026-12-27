# Sprite Color Overlay

**Shader:** `Espale/Sprite Color Overlay`

A lit sprite that can be covered with a flat color. Use it for damage flashes, combo feedback, afterimages and silhouettes.

The color is added after the 2D lights, so a white flash is fully white even in the dark. The sprite's transparency doesn't change.

## Properties

| Property | Reference | Default | Range | Description |
| --- | --- | --- | --- | --- |
| Overlay Color | `_OverlayColor` | white | HDR | The color to cover the sprite with. |
| Overlay Strength | `_OverlayStrength` | `0` | 0 to 1 | `0` is the normal sprite, `1` is a flat color. Animate this one. |
| Mask, Normal Map | `_MaskTex`, `_NormalMap` | | | The same as in URP's `Sprite-Lit-Default`. Secondary textures of the sprite are used automatically. |

A flash that fades out:

```csharp
private IEnumerator Flash(float duration)
{
    var material = spriteRenderer.material;
    for (var time = 0f; time < duration; time += Time.deltaTime)
    {
        material.SetFloat("_OverlayStrength", 1f - time / duration);
        yield return null;
    }
    material.SetFloat("_OverlayStrength", 0f);
}
```

## Tips

- Lighting needs the 2D Renderer. With the Universal Renderer, or in Unity 6, the sprite is drawn unlit.
