# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.2.0] - 2026-12-26

### Added

- Added JSON saves to `SaveUtilities`. Pass `SaveFormat.Json` to the new `SaveValue` and `ReadValue` overloads to use Unity's `JsonUtility` and a `.json` file. This is recommended for new saves, because reading a tampered binary file can run code. Without a format, both methods still use the binary `.save` files. Reading with `SaveFormat.Json` never opens a `.save` file, so a game that switches formats has to migrate its old saves itself.
- Added `SaveUtilities.SaveBytes` and `SaveUtilities.ReadBytes` for pictures and other big data, saved as `.bytes` files.
- Added a `SaveUtilities.ClearValue` overload that takes a `SaveFormat`.
- Added `SaveUtilities.Exists`, `SaveUtilities.Delete`, `SaveUtilities.DeleteFolder` and `SaveUtilities.GetNames`.

### Fixed

- A crash or an error while saving no longer ruins the previous save file. Saves are written to a `.new` file first and then swapped in.
- `SaveUtilities.SaveValue` and `SaveUtilities.ReadValue` no longer leave the file locked when they fail.

## [1.1.0] - 2026-02-2

### Added

- Added a new component called `AnimationCurveRenderer` for drawing `AnimationCurve`s with a `LinerRenderer`.
- Added 2 new constants, `DT_30FPS` and `DT_60FPS`, with the values of delta time of the corresponding frame rate.

### Fixed

- Fixed `BetterDebug.DrawLine` and `BetterDebug.DrawRay` ignoring the duration parameter.

## [1.0.8] - 2025-09-18

### Fixed

- `MathUtilities.ClampAngleNormalized` is now public.

## [1.0.7] - 2025-09-18

### Added

- Added `MathUtilities.ClampAngleNormalized` method. It works the same way as `MathUtilities.ClampAngle` but it normalizes the angle beforehand
- Added `RandomUtilities.Shuffle` and `RandomUtilities.GetShuffled` methods. They both take in `List`s or `Array`s as parameters and shuffle them. `RandomUtilities.Shuffle` replaces the original collection while `RandomUtilities.GetShuffled` returns a new shuffled version of the original collection.

## [1.0.6] - 2025-01-10

### Added

- Added `MathUtilities.IsInClosedRange` method. Does the same thing as `MathUtilities.IsInRange` but the range is closed (end points are included in the range.).

## [1.0.5] - 2024-12-25

### Added

- Added `MathUtilities.RemapUnclamped` method for remapping without clamping the value to the source range.

### Fixed

- Fixed `MathUtilities.Remap` not working as intented.

## [1.0.4] - 2024-12-19

### Removed

- Removed auto prefab instantiating system from `Singleton` as it was not functioning properly.

## [1.0.3] - 2024-05-08

### Added
- Added `MathUtilities.BezierInterpolation` method for interpolating between two ends of a [Bézier curve](https://en.wikipedia.org/wiki/B%C3%A9zier_curve).

## [1.0.2] - 2024-04-29

### Fixed
- Fixed a stack overflow issue caused by `MathUtilities.Direction` `Vector2` override introduced in the last patch.

## [1.0.1] - 2024-04-28

### Added
- Added `ClampVector`, `RoundVector` `MinVector` and `MaxVector` methods to the `MathUtilities` class.
- Added `BetterDebug.Ray` and `BetterDebug.Line` methods.

### Changed
- `MathUtilities.Direction` now has a `Vector2` override.
- `RandomUtilities.RandomVector2`, `RandomUtilities.RandomVector3` & `RandomUtilities.RandomVector4` methods now work correctly and the range is now changeable.

### Removed
- Removed `Vector4` overrides for utility methods.

## [1.0.0] - 2024-04-20

The first version got released.
