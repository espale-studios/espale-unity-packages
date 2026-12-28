# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.1.2] - 2026-12-28

### Changed

- Dashed outlines look cleaner. The dashes of a straight line are all the same length and have soft ends, and slanted lines have smoother edges.
- The gaps of dashed outlines are 0.7 times as long as the dashes. They used to be the same length. `SelectionOutline.DashLength` is still the length of a dash.

## [1.1.1] - 2026-12-27

### Added

- Added `OutlineHandle.CollectRenderers`, and a `SelectionOutline.Add` overload that takes it, for outlining objects whose parts change every frame.
- Added dashed outlines with `OutlineHandle.Dashed` and `SelectionOutline.DashLength`.
- Added `OutlineHandle.Overlay` and `OutlineHandle.OverlayAmount`, which draw the visible surfaces of an outlined object once more with a material of your own.
- Added `SelectionOutline.BeforeOutlines` for drawing your own render passes under the lines, and `SelectionOutline.AlwaysDrawMask` for passes that read the outline mask while nothing is outlined.
- Documented the `_EspaleOutlineMask` and `_EspaleOutlineMaskSize` shader globals.

### Changed

- Up to 64 outlines are drawn at once instead of 32.

## [1.1.0] - 2026-12-27

### Added

- Added the `Espale/UI/Frosted Glass` shader for UI panels that blur the game behind them. The `FrostedGlass` component keeps the shared blur running while a panel is enabled, and `BackgroundBlur` or the `BackgroundBlurSettings` component change its look.
- Added `SelectionOutline`, which draws outlines around any set of meshes, skinned meshes or sprites without changing their materials.
- Added the `Espale/Sprite Edge Glow` shader, a lit sprite with colored edges.
- Added the `Espale/Sprite Color Overlay` shader, a lit sprite that can be covered with a flat color, for example for damage flashes.
- Added the `Espale.Shaders.Runtime` assembly. It is only compiled in Unity 2022.3 and 2023, not in Unity 6.

### Changed

- The package now depends on the Universal Render Pipeline `14.0.0`. The existing shaders already needed it to work, so projects that use them don't have to change anything.
- The documentation and repository links in the Package Manager now point to the docs site and this repository.

## [1.0.0] - 2024-04-20

The first version got released.
