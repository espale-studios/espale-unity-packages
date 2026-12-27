# HoldButton

<xref:Espale.UI.HoldButton> makes a button confirm only after it's held down for a while. Use it for actions that shouldn't happen by accident, such as deleting a save.

Create **Espale Studios > UI > Widgets > Hold Button**, or add the component to an existing button.

| Field | Description |
| --- | --- |
| **Hold Duration** | How long to hold before it confirms, in seconds. |
| **Drain Speed Multiplier** | How many times faster the fill drains than it grows, if the button is let go too early. |
| **Fill** | Optional, stretches across its parent while the button is held. |
| **On Confirm** | Invoked when the hold is completed. |

```csharp
holdButton.onConfirm.AddListener(DeleteSave);
```

> [!IMPORTANT]
> Use **On Confirm**, not the button's own **On Click**, which is still invoked by a short click.

It works with mouse and touch. Keyboard and gamepad submit don't start a hold.
