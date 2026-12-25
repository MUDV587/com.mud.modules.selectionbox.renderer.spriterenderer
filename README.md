# MUD.Modules.Box.Renderer.SpriteRenderer

Thin `SpriteRenderer` adapter for `IBoxRenderer` / `BoxSnapshot`: a fill `SpriteRenderer` plus a ring outline `SpriteRenderer`. Dashed, dotted and rounded outlines are drawn by a procedural shader; square solid outlines use a 9-sliced ring sprite (the `NineSlice` sprite when supplied, otherwise a runtime-generated border ring).

![SpriteRenderer Renderer Demo](Documentation~/screenshot.png)

## Requirements

- Unity **2022.3 LTS** or newer.
- [`com.mud.modules.box.core`](https://github.com/MUDV587/com.mud.modules.box.core) 0.2.0

## Installation

### Package Manager (Git URL)

1. Open **Window > Package Manager**.
2. Click **+**.
3. Choose **Add package from git URL...**.
4. Enter:

```text
https://github.com/MUDV587/com.mud.modules.box.renderer.spriterenderer.git#v0.1.1
```

### manifest.json

Add this entry to `Packages/manifest.json`:

```json
"com.mud.modules.box.renderer.spriterenderer": "https://github.com/MUDV587/com.mud.modules.box.renderer.spriterenderer.git#v0.1.1"
```

## Usage

Add `SpriteSelectionBoxRenderer` to a GameObject, assign `fillRenderer` and `outlineRenderer` (two child `SpriteRenderer`s with a sprite, or assign `defaultSprite` / `outlineSprite`), then pass the component to a driver:

```csharp
using MUD.Modules.Box.Renderer.SpriteRendererBackend;
using MUD.Modules.SelectionBox;

var renderer = gameObject.AddComponent<SpriteSelectionBoxRenderer>();
driver.SetRenderer(renderer); // SelectionBoxDriver from com.mud.modules.selectionbox.core
```

Assign `targetCamera` (falls back to `Camera.main`), `worldY` and `screenDistance` as needed.

## Supported features

| Feature | Supported | Notes |
|---|---|---|
| `Screen` | Yes | Rendered on a camera-facing quad at `screenDistance`; corners are projected from screen pixels, exact for orthographic, perspective and rotated cameras. |
| `WorldXZ` | Yes | Drawn on the XZ plane at `worldY`; fill and outline use their own `Layering` ZOffset. |
| `Fill` | Yes | Fill sprite, 9-sliced (`Sliced` draw mode) at the projected size. |
| `Stroke` | Yes | Inside-style outline. Dashed, dotted and rounded outlines are drawn by a procedural shader; a square solid outline uses a 9-sliced ring sprite (`NineSlice` when supplied, otherwise a runtime-generated border ring whose border thickness follows `StrokeWidth`). |
| `ScreenPixelStroke` / `WorldUnitStroke` | Yes | Stroke width is converted with pixels-per-unit at the rect center: the procedural shader receives it in world units, the runtime border ring bakes it into its border thickness. |
| `Layering` | Yes | `Fill`/`Outline` sorting layer and order apply; `WorldXZ` ZOffset applies per layer; `Screen` ignores ZOffset. |
| `NineSlice` | Yes | A supplied ring sprite (transparent center, 9-slice border) is used for the square solid outline; a non-zero `border` (L,B,R,T px) creates a runtime copy with that border. |
| `CornerRadius` | Yes | Rounded SDF outline and fill; a nine-slice override sprite stays square. |
| `DashedStroke` / `Dotted` | Yes | Drawn by a procedural outline shader; dash/gap lengths follow `StrokeSpace` and `DashScale`. |
| `DashShape` | Yes | `Basic` and `Rounded` caps in the procedural outline. |
| `AnimatedDash` | Yes | Advances a phase offset on the outline material property block; `DashOffset`, `DashSpeed`, `DashDirection` and `DashTimeSource` apply. |
| `StrokeOffset` | Yes | Insets the fill edge from the stroke's inner edge. |

## Notes and limits

- Requires a camera (`targetCamera`, falling back to `Camera.main`), `fillRenderer` and `outlineRenderer`. Both renderers must have a sprite (or assign `defaultSprite` / `outlineSprite`); these sprites are placeholders only: the fill shape comes from `fillRenderer`'s sprite, while solid outlines always come from the runtime ring or `NineSlice`, so a filled sprite assigned to `outlineRenderer` never paints over the fill and fill/stroke colors stay independent in every line mode.
- The outline border sprite, the dashed outline material and its white sprite are generated at runtime and cached; they are destroyed on `Dispose`/`OnDestroy`.
- Dashed/dotted outlines ignore `NineSlice`; the nine-slice override only applies to `Solid` (and stays square instead of using `CornerRadius`).
- The outline border is rounded to an 8 px texture border; the border world thickness follows pixels-per-unit at the rect center.
- Visibility: `Apply` sets visibility from `snapshot.IsVisible`. `SetVisible(false)` hides immediately until the next `Apply`; `SetVisible(true)` cannot show a hidden snapshot.
- Stroke width uses pixels-per-unit at the rect center; on a strongly tilted `WorldXZ` plane screen-pixel thickness varies slightly across a large rect.
- The procedural outline shader is loaded from `Resources/SelectionBoxSpriteOutline` (falling back to `Shader.Find("MUD/SelectionBox/SpriteOutline")`); the scene materials are restored on `Dispose`/`OnDisable`.

## Sample

`RenderSpriteRendererDemo` (in `Samples~/RenderSpriteRendererDemo`) is a renderer-only demo: hidden by default, left-drag creates up to eight recycled boxes, and the panel toggles `Space`, fill/stroke, colors, line modes, dash controls, caps, corner radius, stroke offset and orders on an orthographic camera.

## License

MIT. See [LICENSE](./LICENSE).
