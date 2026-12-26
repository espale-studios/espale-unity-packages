# SaveUtilities

<xref:Espale.Utilities.SaveUtilities> saves single values to files and reads them back. It's meant for small amounts of data such as settings, unlocked levels or a high score.

```csharp
using Espale.Utilities;

// Save
SaveUtilities.SaveValue("settings/music_volume", 0.8f, SaveFormat.Json);

// Load, with a default for when the file doesn't exist yet
float volume = SaveUtilities.ReadValue("settings/music_volume", 1f, SaveFormat.Json);

// Delete
SaveUtilities.ClearValue("settings/music_volume", SaveFormat.Json);
```

## Choose a format

| Format | File | Written with |
|---|---|---|
| `SaveFormat.Json` (recommended) | `.json` | Unity's `JsonUtility` |
| `SaveFormat.Binary` (default) | `.save` | .NET's `BinaryFormatter` |

Binary is used when you don't pass a format, so games that already use `SaveUtilities` keep working. Use JSON for new saves: you can open and read the files, and loading one can't run code.

Use the same format to save and to read a value.

### Switch an existing game to JSON

`SaveFormat.Json` only ever reads the `.json` file, so switching formats doesn't carry old saves over. If players already have `.save` files you want to keep, migrate them yourself, for example once at startup:

```csharp
if (!SaveUtilities.Exists("progress", SaveFormat.Json) && SaveUtilities.Exists("progress", SaveFormat.Binary))
{
    var old = SaveUtilities.ReadValue("progress", new Progress());
    SaveUtilities.SaveValue("progress", old, SaveFormat.Json);
}
```

This still reads a binary file, so it has the same risk as any binary save. Check first that JSON can store everything in your saved types (see [What you can save](#what-you-can-save)).

## Where the files go

Each value is written to its own file at:

```
<Application.persistentDataPath>/saves/<fileName>.json
<Application.persistentDataPath>/saves/<fileName>.save
```

- `fileName` can contain `/` to group saves into folders. Missing folders are created when you save.
- Saving `null` logs a warning in the editor and writes nothing.
- `ReadValue` returns `defaultValue` when the file doesn't exist.

## When something goes wrong

- **Saving** throws an exception if the value can't be written. Saves are written to a `.new` file first and then swapped in, so the previous save stays intact.
- **Reading JSON** logs a warning and returns `defaultValue` if the file is broken.
- **Reading binary** throws an exception if the file is broken.

## What you can save

Built-in types such as `int`, `float`, `bool` and `string`, arrays and lists of them, or your own classes and structs marked `[System.Serializable]`.

```csharp
[System.Serializable]
public class Progress
{
    public int level;
    public float bestTime;
    public string[] unlockedSkins;
}

SaveUtilities.SaveValue("progress", progress, SaveFormat.Json);
var loaded = SaveUtilities.ReadValue("progress", new Progress(), SaveFormat.Json);
```

### JSON

JSON saves the fields Unity can serialize: public ones, and private ones marked `[SerializeField]`. Unity types like `Vector2` and `Color` work.

> [!WARNING]
> `JsonUtility` skips these without an error when they are inside your type:
> - dictionaries
> - properties
> - types not marked `[System.Serializable]`
> - the extra fields of a subclass stored in a list of its base class
>
> If the value itself can't be saved, such as a dictionary passed straight to `SaveValue`, it throws a `NotSupportedException`.

### Binary

Binary saves every field, private ones and dictionaries included. Unity types like `Vector2`, `Color` or `GameObject` are not marked serializable for `BinaryFormatter`. Store their fields (for example `x` and `y`) in your own serializable type instead.

> [!CAUTION]
> `BinaryFormatter` can run code while it reads a file. Only load save files your game wrote itself, and never load files downloaded from other players or the internet.

## Pictures and big data

`SaveBytes` and `ReadBytes` store raw bytes in a `.bytes` file. `ReadBytes` returns `null` when there is no file.

```csharp
SaveUtilities.SaveBytes("slot1/thumbnail", texture.EncodeToPNG());
byte[] png = SaveUtilities.ReadBytes("slot1/thumbnail");
```

## Manage save files

```csharp
SaveUtilities.Exists("slot1/progress");                      // is anything saved under this name?
SaveUtilities.Exists("slot1/progress", SaveFormat.Json);     // is there a JSON value?
SaveUtilities.ClearValue("slot1/progress", SaveFormat.Json); // deletes the JSON value only
SaveUtilities.Delete("slot1/progress");                      // deletes both formats and the bytes
SaveUtilities.DeleteFolder("slot1");                         // deletes the folder and everything in it

foreach (var name in SaveUtilities.GetNames("slot1"))
    Debug.Log("slot1/" + name);
```

`GetNames` returns names without the folder or extension, and skips subfolders.

## Keep save files compatible

Players keep their save files when they update your game. If you change a saved class, old files must still load:

- Add new fields instead of renaming or removing old ones.
- Keep the class name and namespace the same (binary only).
- Use a version field if you need to migrate data. `SaveUtilities.SemanticVersionData` can compare `major.minor.patch` version strings (each part must be a whole number, so `Application.version` needs that format too):

```csharp
var saved = new SaveUtilities.SemanticVersionData("1.2.0");
var current = new SaveUtilities.SemanticVersionData(Application.version);

if (saved.CompareTo(current) < 0)
{
    // The save was written by an older version of the game.
}
```
