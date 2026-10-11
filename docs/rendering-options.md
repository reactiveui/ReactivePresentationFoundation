# RPF rendering

SkiaSharp 4 is the portable backend. RPF.Rendering.Skia supplies headless rendering. RPF.Wpf.Skia renders the independent visual tree, measures text and performs hit testing. RPF.Platform presents CPU frames using the Rust host.

Portable rendering currently supports rectangles, solid brushes, text and nested layout offsets. Pixel and text tests use native Skia. Advanced geometry, effects, brushes, editing and WPF metric parity require more implementation.

Linux optionally uses `libfontconfig.so.1` to discover an exact installed family because the minimal Skia native package does not discover system fonts. Fontconfig selects the nearest available weight, stretch and slant within that family; an unrelated substitute is rejected. The complete Fontconfig face index is passed to Skia, preserving both collection faces and named variable-font instances. Skia applies Fontconfig synthetic bold (`embolden`) and synthetic italic (a horizontal shear in `matrix`) to glyph rendering and ink measurement. Shaping uses the selected face's OpenType advances. Other matrix transformations are ignored. The bindings use source-generated interop compatible with Native AOT; this does not establish all-platform Native AOT execution evidence.

Explicit `RPF_FONT_PATH`, `RPF_FONT_BOLD_PATH`, `RPF_FONT_ITALIC_PATH` and `RPF_FONT_BOLD_ITALIC_PATH` settings take precedence for the primary font. If Fontconfig is unavailable, too old to provide weight conversion, or the requested family is absent, primary selection uses the deterministic DejaVu/Liberation family-category fallback. Install `fonts-dejavu-core` and `fonts-dejavu-extra` for regular, italic, bold, and bold-italic variants, plus `fonts-noto-cjk` and `fonts-noto-color-emoji` for the tested glyph fallback ranges.

Glyph fallback checks known Noto CJK and color emoji files first. If those files cannot cover a grapheme, Fontconfig ranks installed candidates using the requested family, weight, stretch and slant. Skia verifies that a single selected face covers every independently rendered scalar in the grapheme. Fontconfig supplies the fallback face's own synthetic bold and horizontal shear, and measurement and drawing use the same face. Emoji presentation selection and full WPF text metrics remain further work.

The requested-face cache retains at most 32 exact family and style identities. Inserting another identity evicts an earlier entry, and each evicted face remains alive as long as its consumers reference it. The Linux fallback caches retain up to 32 Fontconfig faces and 1,024 short request and grapheme results, including misses. Restart the application after changing fonts or Fontconfig configuration.

The native Windows path retains Microsoft WPF rendering. RPFBackend=Portable selects portable rendering on Windows. GPU presentation and performance claims require measurement.

All first-party native code is Rust. SkiaSharp supplies external native rendering dependencies. The reactive core remains C# and is independent of Skia.
