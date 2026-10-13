# RPF rendering

SkiaSharp 4 is the portable backend. RPF.Rendering.Skia supplies headless rendering. RPF.Wpf.Skia renders the independent visual tree, measures text and performs hit testing. RPF.Platform.Rust presents CPU frames using the Rust host.

Portable rendering currently supports rectangles, solid brushes, text and nested layout offsets. Pixel and text tests use native Skia. Advanced geometry, effects, brushes, editing and WPF metric parity require more implementation.

Linux uses explicit installed TrueType fonts because the minimal Skia native package does not discover system fonts. Install `fonts-dejavu-core` and `fonts-dejavu-extra` for regular, italic, bold, and bold-italic variants, plus `fonts-noto-cjk` and `fonts-noto-color-emoji` for the tested fallback ranges; alternatively set the matching `RPF_FONT_*_PATH` variables to font files. Measurement and rendering use the same resolved typeface. Custom font families and full fallback remain further work.

The native Windows path retains Microsoft WPF rendering. RPFBackend=Portable selects portable rendering on Windows. GPU presentation and performance claims require measurement.

All first-party native code is Rust. SkiaSharp supplies external native rendering dependencies. The reactive core remains C# and is independent of Skia.
