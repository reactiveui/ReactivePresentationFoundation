# GlyphTypeface native contract oracle

This Windows-only TUnit project pins Microsoft.WindowsDesktop.App 10.0.13 with roll-forward disabled and references no RPF product assembly. On 2026-11-07 its build completed with zero warnings/errors and all 510 tests passed without skips.

`GlyphTypefaceContractTests.cs` contains the initial portable implementation slice: initialization and failure/retry state, file URI identity, equality, Unicode character-map behavior, readonly metric dictionary behavior, horizontal advance and leading-bearing normalization, and fresh readonly font streams. `GlyphTypefaceFragmentContractTests.cs` checks zero-face fragments and malformed fragment syntax on both implementations. `GlyphTypefaceEmbeddingContractTests.cs` checks OS/2 embedding flag precedence, modifiers and short tables, including nonzero physical padding. `GlyphTypefaceRightBearingContractTests.cs` checks TrueType right bearings and malformed glyph ranges. `GlyphTypefaceDecorationContractTests.cs` checks underline and strikethrough values, fallbacks and rounding. `GlyphTypefaceLineMetricContractTests.cs` checks height and baseline selection, normalization and edge cases. `GlyphTypefaceSymbolContractTests.cs` checks observed symbol classification for supported fonts. `GlyphTypefaceLetterHeightContractTests.cs` checks capital and x-height selection and fallbacks. `GlyphTypefaceFaceTraitsContractTests.cs` checks style, weight and stretch normalization. `GlyphTypefaceNativeTests.cs` records separate native cases for simulations and unsupported face-index cases, which remain outside the current implementation slice.

The tests link the existing self-authored `OpenTypeGeometryOracle/Fixtures/ControlledTrueTypeFont*.cs` builders. Those builders create complete checksum-adjusted standalone TrueType files with seven glyphs and known format-4 cmap, advances, side bearings, outlines and font metadata. They do not copy installed or third-party font content. Every native font source uses its own temporary directory; cleanup happens after all assembly tests because native font caches retain mappings. Creating a new font after a directory has already entered the native font collection cache can otherwise observe stale collection state.

Run from the repository root:

```powershell
dotnet build validation/GlyphTypefaceOracle/GlyphTypefaceOracle.csproj -c Release -m:1 -nr:false -p:UseSharedCompilation=false
dotnet validation/GlyphTypefaceOracle/bin/Release/net10.0-windows/GlyphTypefaceOracle.dll --progress off --output Minimal
```

The portable contract source can be linked with the controlled fixture and `FixtureFileLifetime.cs` into an RPF test project. Native-only cases should remain separate until their implementations are present. These tests establish the stated fixture behavior, not complete `GlyphTypeface`, font-format or platform parity.

Important observations:

- Before or during initialization, getters throw `InvalidOperationException` with the initialization-incomplete message. Setters require initialization even before validating their arguments. A failed `EndInit` leaves the transaction open, so correcting the URI or style permits retry.
- `CharacterToGlyphMap` returns the same object on repeated access and contains only nonzero mappings. Negative keys throw `OverflowException`; absent nonnegative keys return false/zero from `TryGetValue` and throw `KeyNotFoundException` from the indexer. Both character and metric maps implement pair containment by key alone, ignoring the supplied value.
- Metric getters return fresh readonly views. Invalid direct glyph indexing throws `ArgumentOutOfRangeException` for `glyphIndex`; `ContainsKey` and `TryGetValue` simply report absence.
- For the 1000-unit fixture, glyph one has advance 0.6, left bearing 0.12 and right bearing 0.08. Bold yields advance 0.62 with the same bearings; italic yields right bearing -0.123; bold-italic yields advance 0.62 and right bearing -0.13. Simulations must not be silently ignored.
- `GetFontStream` returns a new readonly, seekable stream each time. After atomically moving the original source and writing replacement bytes at its URI, it opens those replacement bytes while the initialized face retains its original glyph count and metrics. An immutable initialization snapshot alone does not match this stream behavior.
- Embedding permissions prefer editable over preview/print over restricted. An absent or very short OS/2 table yields restricted rights. When its declared length is nine bytes, WPF reads the following physical byte as the low flag byte, even when that padding is nonzero.
- For the tested TrueType fonts, the right bearing uses the glyph header's horizontal width even when it differs from the outline or has inverted bounds. Missing or invalid glyph ranges use a zero width. CFF and variable-font behavior is outside these tests.
- Decoration positions are signed while thicknesses are unsigned. Missing or short metadata tables, and zero thickness values, use synthesized defaults; midpoint rounding for underline defaults is away from zero.
- Height and baseline use typographic or Windows OS/2 line metrics according to `USE_TYPO_METRICS`, with an `hhea` fallback when the table is missing or the Windows pair is zero. The tested line-gap values do not affect either metric.
- For the tested fonts, symbol classification uses the PANOSE pictorial family or the selected cmap encoding. The PANOSE signal is ignored when the OS/2 table is shorter than 78 bytes. Symbol-only font loading remains outside the supported subset.
- Capital and x heights use valid OS/2 values, then the corresponding mapped TrueType glyph's header maximum, then floored defaults. Each property resolves its fallback independently; CFF glyph-derived fallback is not yet supported.
- Face style, weight and stretch use a complete OS/2 table or fall back to the `head` style flags. Variable-font named instances and simulated faces are outside these tests.

The pinned source references are [GlyphTypeface.cs](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/GlyphTypeface.cs) and [FontFaceLayoutInfo.cs](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/FontCache/FontFaceLayoutInfo.cs).

Mtpunittestmcp was used to inspect the native Cobertura run. Framework code is not instrumented by that run, so it contains no `GlyphTypeface` coverage percentage. Native WPF runs only on Windows; no Linux/macOS runtime claim is made for this oracle.
