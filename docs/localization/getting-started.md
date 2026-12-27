# Setup and first key

## The localization folder

The first time anything reads localization data in the editor (opening one of the editor windows, or entering play mode with a `TextLocalizer` in the scene), the package creates this folder in your project:

```
Assets/
└── Localization/
    ├── csv_generator.py          Python helper, editor only
    ├── lng_file_generator.py     Python helper, editor only
    └── Resources/
        ├── _keys.txt             one key per line
        ├── _languages.txt        list of language files, used by builds
        └── en.txt                English values, one per line
```

It starts with English and the two built-in keys, `lng_name` and `lng_error`. Commit the whole `Assets/Localization` folder to version control.

> [!IMPORTANT]
> The language files must stay in `Assets/Localization/Resources/`. Builds load them with `Resources.Load`, and the editor reads them from that exact path.

## Built-in keys

| Key | Value |
| --- | --- |
| `lng_name` | The language's own name, such as `English` or `Türkçe`. Use it in language pickers. |
| `lng_error` | The text shown when a key has no value, such as `Localization Error`. |

Every language needs both. They can't be removed.

## Add a language

1. Open **Espale Studios > Localization > Language Manager**.
2. Pick the language, type its name (for `lng_name`) and its error message (for `lng_error`).
3. Select **Add "<Language>" language** and confirm. A new `<iso-code>.txt` file is created, for example `tr.txt` for Turkish.

## Add your first key

1. Open **Espale Studios > Localization > Key Editor**.
2. Type a key name, for example `menu_play`, and select **Add New Key**.
3. Fill in the value for each language and select **Update Values**.

Key names are stored in lower case and spaces become underscores, so `Menu Play` becomes `menu_play`.

## Show it on screen

Add a **Text Localizer** component to a GameObject with a TextMeshPro UI text or a legacy `Text`, and pick `menu_play` in its **Key** field. See [Text Localizer component](text-localizer.md).

## Pick the language at startup

The current language is English when the game starts. Call `LoadSavedOrSystemLanguage` once when the game boots to switch to the language the player chose before. If there isn't one, it uses the player's system language, and if your game doesn't have that either, English:

```csharp
using Espale.Localization;
using UnityEngine;

public static class LanguageBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void LoadLanguage() => Localizator.LoadSavedOrSystemLanguage();
}
```

When the player picks a language, save it:

```csharp
Localizator.SetCurrentLanguage(Language.Turkish);
Localizator.SaveCurrentLanguage();
```

The language is saved in `PlayerPrefs` as its ISO code, such as `en`. If your game already saves the same code under a key of its own, set `Localizator.SavedLanguageKey` to that key before you call either method, so that players keep their language. If your game keeps its settings somewhere else, save the language there and call `SetCurrentLanguage` yourself.

See [Scripting](scripting.md) for the rest of the API.
