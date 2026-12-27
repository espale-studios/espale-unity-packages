# Tooltips

A <xref:Espale.UI.TooltipTarget> shows a text box next to the pointer while the pointer is over it. The box is a <xref:Espale.UI.TooltipView>, shared by every target in the scene.

## Setup

1. Create one **Espale Studios > UI > Widgets > Tooltip** in the scene. It has its own canvas, which is drawn above the others.
2. Add a `TooltipTarget` to any object that has a graphic with **Raycast Target** on.
3. Write its text, or pick a localization key.

| Field | Description |
| --- | --- |
| **Localization Key** | Optional, used instead of the text. See [Localization](../localization/index.md). |
| **Text** | The text of the tooltip. |
| **Centered** | Centers the text instead of aligning it to the left. |

The box grows with its text, moves to the other side of the pointer near the edges and never leaves the screen. If a target is inside another one, the inner one's tooltip is shown.

## Text that changes

Set `textProvider` to create the text in code. It's called about ten times a second while the tooltip is open:

```csharp
tooltipTarget.textProvider = () => $"Costs {NumberFormatter.Format(upgrade.Cost)}";
```

## Changing how it looks

Edit the box in your scene, or make a prefab variant of `Espale Tooltip`. The background is its own child object, **Background**, so that its sprite doesn't affect the size of the box. **Offset** on the `TooltipView` is the distance from the pointer to the box.
