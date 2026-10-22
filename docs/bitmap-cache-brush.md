# BitmapCacheBrush managed contract

The contract is pinned to `Microsoft.WindowsDesktop.App.Ref` **10.0.13**, using
`ref/net10.0/PresentationCore.xml` and the public/protected declarations in the
corresponding reference assembly. Implementation behavior was checked against
[WPF v10.0.13 BitmapCacheBrush](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/BitmapCacheBrush.cs)
and its [generated partial class](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Generated/BitmapCacheBrush.cs).

`System.Windows.Media.BitmapCacheBrush` is a sealed `Brush`. It declares the
parameterless and `Visual` constructors, strongly typed `Clone` and
`CloneCurrentValue`, and these read/write dependency properties:

| Property | Type | Default |
| --- | --- | --- |
| `Target` | `Visual` | `null` |
| `BitmapCache` | `BitmapCache` | `null` |
| `AutoLayoutContent` | `bool` | `true` |

The three public static readonly dependency-property identifiers use their
canonical names. `CreateInstanceCore` supplies the concrete clone instance.
The canonical protected `OnPropertyChanged` override preserves inherited resource
notifications and schedules eligible detached target layout. Exact opacity coercion
has a narrow floating-point comparison suppression: tolerance would admit
values WPF rejects, including the representable double immediately below one.
The target constructor retains the supplied visual; a null target is accepted.
Inherited `Opacity` remains fixed at `1`; its other valid double values throw
`InvalidOperationException` during coercion. Inherited `Transform` and
`RelativeTransform` default to `null` and reject every nonnull transform,
including `Transform.Identity`. Direct `SetValue` follows those same restrictions.

Cloning uses the existing Freezable graph: cache settings are deep copied,
visual references are retained, and clones are mutable. A nonnull visual is a
dispatcher-bound dependency object and prevents freezing. Clearing the target
allows a brush with a freezable cache to freeze recursively. Child cache changes
propagate through current ownership; replacement releases the old child edge.
No new resource graph or public helper API is introduced.

## Presentation backend work

Skia now provides [bounded per-paint bitmap snapshots](bitmap-cache-brush-rendering.md)
for supported target content. Persistent raster caching, compositor resources,
complete invalidation and native device policies remain separate work.
`AutoLayoutContent` schedules detached UIElement measurement and arrangement as
described in [BitmapCacheBrush detached layout](bitmap-cache-brush-layout.md). WPF's internal auto-wrapping and
composition channel machinery are not public managed API and are not emulated.

Backend work must preserve the distinct cache coordinate rules. WPF's
[native realization](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/WpfGfx/core/resources/BitmapCacheBrush.cpp)
scales the cache surface to destination sizing width/height without translating
by the sizing rectangle origin. Its
[cache traversal](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/WpfGfx/core/uce/drawingcontext.cpp)
renders target root content directly, bypassing root node properties while
traversing children normally. A VisualBrush alias would not implement these rules.
Native filtering, DPI, snapping, ClearType and device allocation policies still
need separate comparison and verification.

`BitmapCacheBrushTests` covers defaults, direct dependency-property assignment,
inherited coercion, target identity, independent cloned cache settings, mutable
clones of frozen brushes, freeze rejection for visual targets, and child change
ownership. These tests make no rendering claim.
