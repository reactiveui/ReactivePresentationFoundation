# RPF rendering

SkiaSharp 4 is the portable backend. RPF.Rendering.Skia supplies headless rendering. RPF.Wpf.Skia renders the independent visual tree, measures text and performs hit testing. RPF.Platform.Rust presents CPU frames using the Rust host.

Portable rendering currently supports rectangles, solid brushes, text and nested layout offsets. Pixel and text tests use native Skia. Advanced geometry, effects, brushes, editing and WPF metric parity require more implementation.

The native Windows path retains Microsoft WPF rendering. RPFBackend=Portable selects portable rendering on Windows. GPU presentation and performance claims require measurement.

All first-party native code is Rust. SkiaSharp and HarfBuzz supply external C/C++ native dependencies. The reactive core remains C# and is independent of Skia.
