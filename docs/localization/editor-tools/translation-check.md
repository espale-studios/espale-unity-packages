# TranslationCheck

**Espale Studios > Localization > Translation Check** compares every language with a reference language and lists the mistakes it finds. It never changes a file.

| Setting | Description |
| --- | --- |
| **Reference Language** | The language the others are compared with. English by default. |
| **Fonts** | The TextMeshPro fonts your game uses. Leave it empty to skip the font check. |
| **Use Global Fallbacks** | Also search the fallback and default fonts in the TextMeshPro settings, as TextMeshPro does. Turn it off to find characters that would show in a different font than yours. |

Select **Check** to read the files again and list the issues. Click a key to open it in the [Key Editor](key-editor.md).

## What it finds

- **Missing or extra lines:** a language file whose line count differs from `_keys.txt`. See [File format](../file-format.md).
- **Shifted values:** a run of values that fit the reference language better a few lines above or below. It relies on values with tags, placeholders or numbers, so a file with few of them can hide a shift. The mistake is at the listed key or above it, and nothing below that key is compared until you fix it.
- **Lost tags and placeholders:** rich text tags such as `<b>` and placeholders such as `{0}` that are missing from the translation, or only exist there. Line breaks are not compared.
- **Broken placeholders:** a stray `{` or `}` that stops `{0}` from working.
- **Missing characters:** characters that none of the font, its fallbacks and the global fallbacks can display. Dynamic fonts are searched through their font file, so the check adds nothing to their atlas.
- **Empty and repeated keys** in `_keys.txt`.

Values that aren't translated yet are skipped. Use the [Key Browser](key-browser.md) to find those.
