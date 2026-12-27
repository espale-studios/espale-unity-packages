# HyperLink

<xref:Espale.UI.HyperLink> makes words in a TextMeshPro text clickable.

1. Mark the words with TextMeshPro's link tag: `Visit <link=shop>the shop</link>!`
2. Add a `HyperLink` to the text's object.
3. Add an entry to **Links** with the same name, `shop`, and set its **On Click**.

| Field | Description |
| --- | --- |
| **Link Color** | Color of the links. |
| **Add Underlines**, **Make Bold** | Style of the links. |
| **Links** | The names and what happens when they're clicked. |
| **On Link Click** | Invoked with the name for every link, including the ones that aren't in the list. |

```csharp
hyperLink.onLinkClick.AddListener(linkName => Debug.Log($"Clicked {linkName}"));
```

The style is added while the text is drawn, so `text.text` never changes and you can set it at any time, for example with a [TextLocalizer](../../localization/text-localizer.md).

It works on every type of canvas, as long as **Raycast Target** is on. For a 3D text, add a collider to the text and a `PhysicsRaycaster` to the camera.
