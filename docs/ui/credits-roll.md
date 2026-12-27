# CreditsRoll

<xref:Espale.UI.CreditsRoll> rolls your credits up from the bottom of the screen.

1. Create **Espale Studios > UI > Widgets > Credits Roll**.
2. Edit the texts under **Content**. They're regular objects in a vertical layout, so you can also add images.
3. Set **Next Scene Name**, or use **On Finish** to decide what happens at the end.

| Field | Description |
| --- | --- |
| **Speed** | Canvas units per second. |
| **Speed Up Multiplier** | How many times faster it rolls while it's sped up. |
| **Speed Change Duration** | How long it takes to change between the two speeds, in seconds. |
| **Start Delay**, **End Delay** | How long to wait before and after the roll, in seconds. |
| **Next Scene Name** | Optional, opened with the [LoadingScreen](loading-screen.md) at the end. |
| **On Finish** | Invoked once when the credits are over or skipped. |

The roll starts each time the object is enabled. If the scene was opened with the `LoadingScreen`, it waits for the screen to fade out first.

## Input

Holding the pointer down on the credits speeds them up. Connect other buttons yourself:

```csharp
private void Update()
{
    credits.SpeedUp = speedUpInput.action.IsPressed();
    if (skipInput.action.WasPressedThisFrame()) credits.Skip();
}
```
