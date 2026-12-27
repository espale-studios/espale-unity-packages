# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.2.1] - 2026-12-27

### Added

- `LoadingScreen` can be subclassed. Override `Cover`, `LoadScene`, `WaitUntilReady`, `Uncover` and the other steps to replace a part of it, and put the subclass on the `Custom Loading Screen` prefab.
- Added `LoadingScreen.Load` overloads with a callback that runs once the screen covers everything, for example to save the game. If the callback throws an exception, the old scene is shown again.
- Added `LoadingScreen.CoverStart`, which covers the first scene of the game until it's ready.
- Added `UILayerManager.Clear`, which forgets every layer without hiding them.

### Changed

- The canvas and the canvas group of `LoadingScreen` are optional.
- `LoadingScreen.Load` logs an error and does nothing if the scene isn't in the Build Settings. It used to fade in and out first.

### Fixed

- `LoadingScreen` no longer stays on, invisible, after a scene is loaded. It kept blocking the clicks on the UI below it.

## [1.2.0] - 2026-12-27

### Added

- Added `LoadingScreen`, which loads scenes behind a fade without any scene setup.
- Added `TooltipTarget` and `TooltipView` for tooltips.
- Added `CreditsRoll` for rolling credits.
- Added `HoldButton`, a button that has to be held down to confirm.
- Added `HyperLink` for clickable words in a text.
- Added `CurvedText` for bending a text along an arc.
- Added the "hide while asleep" option to `UILayer`, off by default.

### Changed

- The package now needs `com.espale.utilities` 1.3.0.
- `UILayer.Awake` is now virtual. Classes that hide it with `new` keep working.

### Fixed

- Fixed destroyed UI Layers staying in the `UILayerManager` stack after a scene change. If the focused layer is destroyed with its scene, the top layer of the ones left gets the focus.
- Fixed the UI Layer stack being kept between play modes when domain reload is turned off.
- Removed the leftover `Graph` prefab, which had missing scripts and caused warnings in builds.
- Fixed the documentation and repository links of the package.

## [1.1.2] - 2026-08-19

### Fixed

- Fixed UI Layer's "block layers below" functionality not working as intended.


## [1.1.1] - 2025-01-15

### Fixed

- Fixed `MultiSelectDropdown.onSelectionChanged` event not getting invoked consistently.

## [1.1.0] - 2025-01-15

### Added

- Added `MultiSelectDropdown` widget.
- Added `SetIsOnStateInstantly` method to `Toggle` for setting the state without animations.

### Changed

- Removed the "new" prefix from newly created UI elements.

## [1.0.4] - 2024-12-27

### Added

- `UILayer` now has `public` methods for both hiding and focusing on itself (`HideIfFocused()`, `Hide()`, `Focus()`).

## [1.0.3] - 2024-12-25

### Changed

- `UILayer`'s will now auto-disable when a scene starts, if it's not the default active layer.
- Changed the `canvasGroup` and `canvas` variables from `private` to `protected` to make implementing custom UI Layers easier.

## [1.0.2] - 2024-12-20

### Added
- Added `UILayerManager.HideLayer(UILayer)` method to specify the layer to hide.
- Added `UILayerManager.ToggleLayer(UILayer)` method to toggle a layers visibility.
- Added a boolean field called `defaultActiveLayer` to `UILayer`, which specifies whether the layer blocks the layers below it, in terms of interactivity.

### Changed
- Renamed `UILayerManager.HideLayer()` to `UILayerManager.HideTopLayer()` to be more clear.
- `UILayerManager` is no longer a singleton, it's a static class now. Yet, it still inherits from `MonoBehaviour` so that its methods can be called from Prefabs with the component.


## [1.0.1] - 2024-12-19

### Changed
- Updated `FPSDisplayer` to properly work with the updated version of Espale.Utilities (v1.0.4)


## [1.0.0] - 2024-04-20

The first version got released.
