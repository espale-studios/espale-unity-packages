# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.1.1] - 2026-12-27

### Added

- Added `Localizator.SavedLanguageKey`, the `PlayerPrefs` key that `SaveCurrentLanguage` and `LoadSavedOrSystemLanguage` use.

## [1.1.0] - 2026-12-27

### Added

- Added the Translation Check window (*Espale Studios/Localization/Translation Check*). It finds shifted lines, repeated keys, tags and `{0}` placeholders that don't match the reference language, and characters missing from your TextMeshPro fonts.
- Added `Localizator.GetFormattedString` for values with `{0}` placeholders, and `TextLocalizer.SetArguments` for doing the same on a label.
- Added `Localizator.GetStringOrDefault`, which returns your own text when a key has no value.
- Added `Localizator.SaveCurrentLanguage` and `Localizator.LoadSavedOrSystemLanguage` for picking the language when the game starts. The package never calls them by itself, so games that already do this are not affected.
- Added `LanguageTools.CultureFromLanguage`.
- Added `KeyEditor.OpenKey`, which opens the Key Editor with a key.

### Changed

- `Localizator.RenameKey` converts the new name to the key format, and refuses empty names and the built-in keys `lng_name` and `lng_error`.
- The links of the package point to the documentation site and to this repository.

### Fixed

- Renaming a key works. `Localizator.RenameKey` refused every unused name and accepted names that were already in use.
- `Localizator.AddLocalizedValue` and `Localizator.AddLocalizedValues` no longer throw an error when the key doesn't exist yet.
- Languages are read correctly in the macOS and Linux editors.
- The Key Browser no longer throws an error when a language file has fewer lines than the keys file.

## [1.0.1] - 2025-06-14

### Fixed

- Fixed an error with the `Localizator` that was causing build errors.

## [1.0.0] - 2024-04-20

The first version got released.
