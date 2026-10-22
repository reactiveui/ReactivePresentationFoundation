# Drawing opacity masks

`DrawingContext.PushOpacityMask(Brush opacityMask)` now retains a real composition
scope. Children are composed into one layer and multiplied by the brush alpha
before that layer returns to the enclosing drawing. Brush color does not tint
the children. Null masks still pair with Pop and automatic closing, using a
save-only path. Mask resources retain identity in DrawingGroup queries and remain
live through the existing weak brush observation and retirement mechanism.

Relative brush coordinates use the enclosed content's geometric bounds. Direct
command playback measures a range from an independent identity transform and
empty clip stack, so enclosing transforms/clips do not redefine those bounds.
Inner transforms/clips participate normally. DrawingGroup playback unions its
children before applying the group's own transform or clip. Bounds and point hits
ignore mask alpha, matching WPF's geometric query behavior.

The renderer preserves its existing command dispatcher for text, images, video,
visuals and native content. Both direct scopes and retained Drawing resources use
the existing brush factory, including gradients and tile brushes. Drawing-mask
resource edges are validated before recursive bounds traversal. Existing visual
and brush guards remain active, and nested command masks are limited to 128 for
bounded renderer recursion. Canvas state unwinds on exceptions. Range measurement
does not copy command arrays; relative bounds are reevaluated from live resources.

This change inherits existing brush rasterization and conservative complex ink
bounds limitations. It does not certify native Windows/macOS output or complete
WPF parity. See the [local validation receipt](validation/drawing-opacity-masks-2026-10-22/README.md).

Pinned WPF v10.0.13 sources:

- [DrawingContext API](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Generated/DrawingContext.cs)
- [Drawing tree recording](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/DrawingDrawingContext.cs)
- [Bounds walker](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/BoundsDrawingContextWalker.cs)
- [Native group content bounds](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/WpfGfx/core/resources/drawinggroup.cpp)
- [Native effect composition](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/WpfGfx/core/uce/drawingcontext.cpp)
