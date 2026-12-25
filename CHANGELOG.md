# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.1.1] - 2026-12-25

### Fixed

- `OnEnable` and `LateUpdate` disable the fill/outline `SpriteRenderer`s while hidden or unsupported.
- Applies serialized `defaultSprite`/`outlineSprite` before capturing base state, and only restores the captured outline scale in `Cleanup`.
- Square solid outlines always use the runtime border ring (or `NineSlice` when supplied), so a filled placeholder sprite on the outline renderer no longer paints over the fill and fill/stroke colors stay independent in every line mode.
- Demo scripts track and display `Last: none / confirmed / cleared` in the stats bar; refreshed README and preview screenshot.

## [0.1.0] - 2026-12-23

### Added

- Initial package: `SpriteSelectionBoxRenderer` with fill/outline `SpriteRenderer`s, procedural dashed/dotted/rounded outline shader and 9-slice ring sprite.
