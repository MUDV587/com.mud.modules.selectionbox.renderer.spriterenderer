# MUD.Modules.SelectionBox.Renderer.SpriteRenderer

Thin `SpriteRenderer` adapter: a fill `SpriteRenderer` plus a ring outline `SpriteRenderer`. The outline is drawn by a procedural shader (solid, dashed, dotted, rounded corners); a 9-sliced ring sprite is used only when the shader is unavailable.

![Demo](Documentation~/screenshot.png)

## Supported features

| Feature | Supported | Notes |
|---|---|---|
| `Screen` | Yes | Rendered on a camera-facing quad at `screenDistance`; corners are projected from screen pixels, exact for orthographic, perspective and rotated cameras. |
| `WorldXZ` | Yes | Drawn on the XZ plane at `worldY`; fill and outline use their own `Layering` ZOffset. |
| `Fill` | Yes | Fill sprite, 9-sliced (`Sliced` draw mode) at the projected size. |
| `Stroke` | Yes | Outline sprite. Solid is 9-sliced at the projected size; dashed/dotted uses a procedural outline shader. |
| `ScreenPixelStroke` / `WorldUnitStroke` | Yes | The stroke width is baked into a runtime-generated 9-slice border sprite using pixels-per-unit at the rect center. |
| `Layering` | Yes | `Fill`/`Outline` sorting layer and order apply; `WorldXZ` ZOffset applies per layer; `Screen` ignores ZOffset. |
| `NineSlice` | Yes | A supplied sprite is used for the outline; a non-zero `border` (L,B,R,T px) creates a runtime copy with that border. |
| `CornerRadius` | Yes | Rounded SDF outline and fill; a nine-slice override sprite stays square. |
| `DashedStroke` / `Dotted` | Yes | Drawn by a procedural outline shader; dash/gap lengths follow `StrokeSpace` and `DashScale`. |
| `DashShape` | Yes | `Basic` and `Rounded` caps in the procedural outline. |
| `AnimatedDash` | Yes | Advances a phase offset on the outline material property block; `DashOffset`, `DashSpeed`, `DashDirection` and `DashTimeSource` apply. |
| `StrokeOffset` | Yes | Insets the fill edge from the stroke's inner edge. |

## Notes and limits

- Requires `targetCamera`, `fillRenderer` and `outlineRenderer`. Both renderers must have a sprite (or assign `defaultSprite` / `outlineSprite`).
- The outline border sprite, the dashed outline material and its white sprite are generated at runtime and cached; they are destroyed on `Dispose`/`OnDestroy`.
- Dashed/dotted outlines ignore `NineSlice`.
- The outline border is rounded to an 8 px texture border; the border world thickness follows pixels-per-unit at the rect center.
- Visibility: `Apply` sets visibility from `snapshot.IsVisible`. `SetVisible(false)` hides immediately until the next `Apply`; `SetVisible(true)` cannot show a hidden snapshot.
- Stroke width uses pixels-per-unit at the rect center; on a strongly tilted `WorldXZ` plane screen-pixel thickness varies slightly across a large rect.

## Sample

`RenderSpriteRendererDemo` toggles spaces, fill/stroke, line modes, dash controls, caps, corner radius, stroke offset and orders on an orthographic camera.
