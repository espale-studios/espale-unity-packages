# CurvedText

<xref:Espale.UI.CurvedText> bends a TextMeshPro text along an arc. It works with UI and 3D texts, also in the editor, and updates when the text changes.

| Field | Description |
| --- | --- |
| **Radius** | Radius of the arc in the text's units. A smaller radius bends more, a negative one bends the other way and 0 is flat. |

Underlines, strikethroughs and highlights aren't bent.

If you move something else together with the text, such as an effect on a letter, `CurvedText.BendVertex` returns where a point of the flat text ends up on the arc.
