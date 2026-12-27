# BufferedAction

<xref:Espale.Utilities.BufferedAction> remembers a button press for a short time. If the player presses jump just before landing, the jump happens on landing instead of getting lost.

```csharp
using Espale.Utilities;
using UnityEngine;
using UnityEngine.InputSystem;

public class Player : MonoBehaviour
{
    [SerializeField] private InputActionReference jumpInput;
    [SerializeField] private BufferedAction jump = new (.15f);

    private void OnEnable()
    {
        jumpInput.action.Enable();
        jump.Connect(jumpInput.action, TryJump);
    }

    private void OnDisable() => jump.Disconnect();
    private void Update() => jump.CheckForBuffer();

    // Returns whether the jump happened.
    private bool TryJump()
    {
        if (!isGrounded) return false;
        // jump here
        return true;
    }
}
```

The action is tried right away when the button is pressed. If it returns `false`, `CheckForBuffer` tries it again every frame until it returns `true` or the time runs out.

| Field | Description |
| --- | --- |
| **Buffer Duration** | How long a press is remembered, in seconds. |
| **Use Unscaled Time** | Ignores `Time.timeScale`, so slow motion and pausing don't make the buffer last longer. |

`Connect` takes an `InputAction` or a `UnityEvent`. For any other input, use `Connect(action)` and call `Press()` yourself. `Cancel()` forgets the current press, for example when the player gets hit.

> [!IMPORTANT]
> Always call `Disconnect` when the owner is disabled or destroyed. Otherwise, the button keeps calling it.
