# Text source desktop-DPI prerequisite

TextSource remains unimplemented. Its three abstract callbacks depend on existing
run/span/buffer types, but its initial PixelsPerDip shares the desktop-DPI source
used by TextRunProperties. RPF currently initializes TextRunProperties with a
96-DPI fallback; it must not be described as universal WPF default behavior.

Pinned WPF v10.0.13 [TextSource](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/textformatting/TextSource.cs)
and [TextRunProperties](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/textformatting/TextRunProperties.cs)
initialize their double fields from
[FontCacheUtil.PixelsPerDip](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/FontCache/FontCacheUtil.cs).
That helper lazily caches desktop vertical DPI using GetDC/GetDeviceCaps and
ReleaseDC, then divides the integer DPI by 96 using float arithmetic. Preserving
that float rounding matters when widening the result to the public double.

RPF's native window backend already samples real window scale. In
`RPF.Platform/PlatformWpfWindow.cs`, RefreshClientGeometry consumes the geometry
Scale and retains it in `_scale`. Rust's Linux winit path supplies scale_factor;
the X11 popup path reads Xft.dpi; macOS popup geometry uses backingScaleFactor;
Windows popup geometry uses GetDpiForWindow. These are existing native sources,
but none is a shared pre-window desktop-scale query today.

A portable initialization service should be owned by Core and registered by
PlatformWpfBootstrap, avoiding a Core-to-backend assembly cycle. Any native startup
query must respect event-loop/main-thread ownership. X11 logical desktop DPI and
Wayland surface/output scale have different availability; a fallback must be
explicit when no native value exists. Do not overwrite a process default with
each arbitrary window's scale: per-window text needs its owning window's scale,
and multi-monitor scale differs from a cached system default. Existing property
objects retain the value captured at construction unless the caller sets it.

Required validation includes non-96 desktop DPI and float rounding, startup before
the first window, native-scale availability/failure, headless fallback, concurrent
initialization, multi-window/monitor ownership and unchanged setter semantics.
Only pixel-scale defaults need a platform source; explicit caller values remain
unrestricted. This investigation adds no native-query stub or guessed TextSource
implementation and does not block the independently valid TextModifier contract.
