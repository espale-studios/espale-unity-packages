# Sprite Edge Glow

**Shader:** `Espale/Sprite Edge Glow`

A lit sprite whose edges light up in a color. Use it to show a state on a character or object, such as being spotted, hovered or powered up.

The glow is drawn inside the sprite's shape, one texture pixel at a time, so it follows the grid of pixel art and needs no empty space around the sprite. It is added after the 2D lights, so it also shows in the dark.

## Properties

| Property | Reference | Default | Range | Description |
| --- | --- | --- | --- | --- |
| Glow Color | `_GlowColor` | red | HDR | Color of the edges. Raise its intensity to make it bloom. |
| Glow Strength | `_GlowStrength` | `1` | 0 to 1 | `0` turns the glow off. Animate this one. |
| Glow Width | `_GlowWidth` | `1` | 1 to 8 | Width in texture pixels. |
| Glow Softness | `_GlowSoftness` | `0` | 0 to 1 | `0` is a solid line, `1` fades towards the inside. |
| Mask, Normal Map | `_MaskTex`, `_NormalMap` | | | The same as in URP's `Sprite-Lit-Default`. Secondary textures of the sprite are used automatically. |

```csharp
spriteRenderer.material.SetFloat("_GlowStrength", isSpotted ? 1f : 0f);
```

## Tips

- In a sprite atlas, leave at least as much padding as the glow width. Otherwise neighboring sprites can hide the glow on edges that touch the sprite's border.
- The cost grows with the width. Keep wide glows to a few sprites.
- Lighting needs the 2D Renderer. With the Universal Renderer, or in Unity 6, the sprite is drawn unlit.
