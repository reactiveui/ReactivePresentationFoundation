# Border rendering

`Border` draws any `CornerRadius` and any `BorderThickness`, as in WPF 11.0.0 (`Border.cs`). The code is split into `Border.cs` (properties, measure and
arrange), `Border.Rendering.cs` (the three ways to draw) and `Border.Geometry.cs` (geometry generation, ported from `GenerateGeometry` and `Radii`).

## What is drawn

- Equal corner radii and equal thickness on all sides: one `DrawRoundedRectangle` with the background and a pen of the (layout rounded) left thickness,
  exactly as RPF drew before. This differs from WPF, which strokes a rectangle inset by half the thickness and draws the background separately.
- Different thickness on the sides with equal, square corners, and an opaque solid color: four lines (one per side with a thickness, pen thickness is
  the side's thickness) and the background rectangle inside the border, as in WPF. With a rounded radius, a translucent color or any other brush the
  geometry path is used.
- Different radii (or one of the cases above): the border ring is one geometry with the outer outline and the inner outline as two figures (even-odd
  fill), the background is the inner outline. The radius of the outer edge is the corner radius plus half the adjacent thickness, and of the inner edge the
  radius minus half of it (not below zero). Radii that would overlap on an edge are scaled so that adjacent arcs meet in one point, so any radius is valid.
- The geometries are frozen and cached; the cache is dropped by every arrange and every property change.
- `CornerRadius` now affects measure and render and is validated (finite and not negative), as in WPF.

## Deviations from WPF

- The uniform case draws one rounded rectangle (see above) instead of WPF's inset stroke and separate background.
- The geometry path is chosen at render time from the current brush, WPF decides at arrange time, so a changed brush type takes effect without an arrange.
- WPF's pen caches (`LeftPenCache` and so on) are not ported; a pen is created per render.
- `Border` has no dash style in WPF and none here.

Verified on Linux. Not verified on Windows or macOS.
