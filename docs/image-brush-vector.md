# Vector ImageBrush playback

`ImageBrush.ImageSource` supports `DrawingImage` alongside existing bitmap sources. The renderer plays the live retained drawing into the brush tile on each render. It does not decode, permanently cache, or replace vector content with a bitmap source.

Drawing bounds retain their original coordinate origin. Relative viewboxes use those full bounds; absolute viewboxes use drawing DIPs. Viewport units, stretch, alignment, repeat and mirrored tiles, brush opacity, and absolute/relative brush transforms use the same mapping as DrawingBrush. Drawing group transforms and opacity compose during playback. A missing drawing, empty drawing bounds, or empty viewbox/viewport produces transparent paint.

Vector ImageBrush and DrawingBrush share drawing graph validation, the active brush reference path, the 64-brush nesting limit, and the aggregate 16,777,216 live tile pixel budget. Individual tile edges are limited to 2048 pixels; large viewports use reduced tile resolution. Recursive drawing graphs and a brush referring to itself through a DrawingImage fail with InvalidOperationException. Unsupported drawing composition and excessive nesting/allocation fail with NotSupportedException. Guard and budget state unwind after exceptions so later rendering can recover.

The supported drawing graph remains the existing DrawingBrush graph: geometry, nested images, drawing groups, and existing video drawing behavior. Group opacity masks, guidelines, and legacy bitmap effects remain unsupported. No dependency properties or public APIs change.

`ImageBrushVectorTests` covers nonzero-origin bounds, absolute cropping, uniform alignment, repeat/mirror behavior, transforms and opacity, transparent content, recursive resource recovery, allocation budget recovery, and live drawing mutations. The former bitmap-suite DrawingImage rejection now checks transparent empty vector playback.
