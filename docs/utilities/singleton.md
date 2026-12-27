# Singleton&lt;T&gt;

<xref:Espale.Utilities.Singleton`1> is a base class for `MonoBehaviour`s that should exist only once and survive scene loads, such as an audio manager or a game state manager.

```csharp
using Espale.Utilities;
using UnityEngine.SceneManagement;

public class GameManager : Singleton<GameManager>
{
    public static GameManager Instance => GetInstance();

    public int score;

    protected override void OnSceneChange(Scene current, Scene next)
    {
        // Find scene objects again here: references to objects in the old scene are gone.
    }
}
```

## How it behaves

- In `Awake`, the first instance becomes the singleton and is marked `DontDestroyOnLoad`.
- Any later instance (for example the copy in a scene you load again) logs a warning in the editor and destroys its own `GameObject`.
- `GetInstance()` is `protected`, so you decide how to expose it. A static `Instance` property, as above, is the usual way. If no instance exists it logs an error in the editor and returns `null`.
- `OnSceneChange(current, next)` runs once in `Awake` and again every time the active scene changes. Override it to refresh scene references.

## Adding your own Awake and cleanup

Override `Awake` and call the base version first. A duplicate still runs the rest of its `Awake` before it's destroyed, so return early if the object isn't the active instance:

```csharp
protected override void Awake()
{
    base.Awake();
    if (!IsActiveInstance) return;
    // your code
}

// Runs when the real instance is destroyed, never for a duplicate.
protected override void OnInstanceDestroyed()
{
    // clear static or shared state here
}
```

Put your cleanup in `OnInstanceDestroyed` instead of `OnDestroy`. In `OnDestroy`, a duplicate would also run it and could clear something the real instance still uses.

> [!NOTE]
> `OnEnable` and `OnDisable` are also used by `Singleton<T>` and aren't virtual. If your class needs them, hide them with `new` and call the base version first. Classes that hide `Awake` with `new` keep working. If your class has its own `OnDestroy`, Unity calls that one, so `OnInstanceDestroyed` only runs if you override `OnDestroy` and call `base.OnDestroy()`.

## Creating the instance

Place the singleton in your first scene, or in every scene you might start the game from while testing. The singleton doesn't create itself: if no instance has been placed, `GetInstance()` returns `null`.
