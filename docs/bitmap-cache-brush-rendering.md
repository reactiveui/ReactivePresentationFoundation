# BitmapCacheBrush Skia playback

The renderer snapshots supported target content into a bounded bitmap on each
paint. Null targets and empty ink paint transparently. An explicit BitmapCache
controls resolution; otherwise a UIElement target's BitmapCache policy is used,
falling back to scale one. Nonpositive scales produce no paint and skip bounds
measurement. Nonfinite scales also produce no paint as a deterministic backend
policy; this is not a verified native WPF equivalence claim.

Source ink is normalized by subtracting its local bounds origin. Target root
position, opacity and renderer clips are bypassed while descendants use ordinary
traversal. UIElement's hidden-content policy remains active: hidden retained root
ink is not replayed through this backend. No assembly identities or public helper
APIs are changed to obtain internal hidden-content access.

The cache surface uses the effective raster scale and rounded-up dimensions,
preserving fractional edge padding. The resulting bitmap maps to destination
width/height at coordinate zero, without translating by destination X/Y, and repeats
outside that period. These rules follow WPF's
[cache realization](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/WpfGfx/core/resources/BitmapCacheBrush.cpp),
[cache surface transform](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/WpfGfx/core/uce/VisualCache.cpp),
[root content traversal](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/WpfGfx/core/uce/drawingcontext.cpp),
and the bitmap realization's default Tile mode in
[api_brush.cpp](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/WpfGfx/core/api/api_brush.cpp).

The existing shared brush path limits nesting to 64 and detects recursive brush
graphs. Visual playback retains its separate 128-node active path. Cache edges are
capped at 2048 pixels using a uniform effective scale, with the shared 16,777,216
live tile pixel budget. These fixed backend limits differ from WPF's per-device,
per-axis allocation policies. Guards and native storage unwind after failures.
Playback borrows the active renderer and outer-root viewport/video ownership scope.

Snapshots observe live source commands, cache settings and target replacement on
subsequent paints. They are not a persistent compositor cache. Native DPI,
filtering precision, ClearType, SnapsToDevicePixels, hidden root replay, complete
visual effects and automatic repaint scheduling for every resource graph remain
open. No complete WPF runtime or prebuilt-library compatibility claim follows
from this bounded implementation.
