# RPF rendering

RPF pins SkiaSharp **4.153.1** and SkiaSharp.HarfBuzz **4.153.1** in `Directory.Packages.props`. The reactive core has no Skia dependency. Rendering adapters compose the portable WPF and platform services.

## Current paths

`RPF.Rendering.Skia` implements the backend-neutral `IFrameRenderer` contract for headless filled rectangles and PNG output. Pixel tests exercise clipping, paint order and source-over alpha with the real native Skia library.

`RPF.Wpf.Skia` traverses actual WPF visuals and drawings after managed layout. It supports a tested subset of paths, strokes, solid/linear-gradient brushes, clips, transforms, opacity and glyph drawings. Geometry services implement bounds, fill/stroke containment and supported boolean operations through Skia. Unsupported effects, opacity masks, brush modes and geometry exports fail explicitly rather than implying rendering parity.

Text formatting uses exact font bytes, Skia font metrics and HarfBuzz glyph shaping. The preview supports ASCII, left-to-right text, uniform fonts and default typography, including wrapping and bounded caret/selection metrics. Unicode/bidi, font fallback, advanced typography, trimming, complex text editing and WPF metric parity need dedicated implementation and fixtures. Tests include actual WPF `TextBlock` layout and pixels; they caught and prevent a doubled glyph-baseline offset.

`RPF.Platform.Rust` renders the laid-out WPF tree into a bounded CPU bitmap and presents its pixels through the Rust `rpf-window` host. There is no GPU surface, retained GPU resource protocol, device-loss handling or measured performance claim. Windows pointer messages are queued so a press and release between frames are both delivered to WPF.

## Dependency boundary

All native code authored in this repository is Rust. SkiaSharp wraps the external C++ Skia library and HarfBuzz supplies external C text shaping. A Rust wrapper would not remove those dependencies. RPF does not ship LibreWPF's C++ MIL renderer or `PresentationNative` as a fallback.

Skia supplies rendering primitives, not WPF dependency-property precedence, binding, layout, XAML/BAML, window management, IME or accessibility. These responsibilities remain in the managed transport and platform adapters. Linux native Skia/HarfBuzz package references are present, but the complete RPF window runtime has only been built and exercised on Windows x64. Linux/macOS native host assets and interactive behavior need their own validation before support claims.
