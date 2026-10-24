# Compatibility receipt: inline collections and text decorations

This receipt records the source behavior and validation for the metrics, `IList`, and inline decoration work. WPF source comparisons are pinned to commit [`4726a1a94599e1c2aa090f5326e2ca930f016c7d`](https://github.com/dotnet/wpf/tree/4726a1a94599e1c2aa090f5326e2ca930f016c7d). The repository does not claim full WPF parity.

## Metrics

`TextDecorationMetrics` carries signed underline and strikethrough centerline offsets plus nonnegative stroke thicknesses in DIPs. `TextServices` requires a backend implementing `ITextDecorationMetricsProvider`, validates finite positions and finite nonnegative thicknesses, and rejects invalid font sizes or missing capabilities. The Skia measurer reads the resolved typeface's native values and preserves their signed offsets unchanged. This follows the observed backend behavior: Skia documents underline and strikeout metrics in terms of stroke edges, but its DirectWrite, FreeType, and CoreText implementations do not apply a consistent half-thickness correction. The raw values are therefore retained; no matched-font Windows oracle is available to establish a universal correction. See [SkFontMetrics.h](https://github.com/google/skia/blob/main/include/core/SkFontMetrics.h).

Decoration layout quantizes font-recommended metrics to 1/300 DIP with midpoint-to-even rounding, clamps recommended thickness to at least one ideal unit, and resolves explicit pen offsets and thicknesses according to pixel, font-recommended, and font-rendering-em-size units. It captures nested scopes independently, preserves overlapping decorations in outer-to-inner order with the defining scope's foreground, and maps decorated substrings to shaped cluster advances while retaining glyph coalescing. Embedded objects receive their own decorated extent. Tests cover invalid and missing backend metrics, signed values, quantization, unit handling, nested scopes, wrapping, live edits, embedded objects, and reentrant drawing callbacks.

## `IList`

`InlineCollection` routes nongeneric `IList.Add` through a typed insertion hook. Existing `Inline` values are inserted directly; strings become implicit `Run` instances and `UIElement` values become implicit `InlineUIContainer` instances. Add returns the inserted index computed at insertion time, including under callback reentrancy. Null and unsupported values fail with the expected argument names, while `Insert` and indexer assignment continue to require an `Inline`. Ownership, document-span insertion, and the established partial-wrapper state when assigning a foreign-owned child are covered by tests.

## Decorations

The decoration property uses a frozen shared empty default with a per-owner mutable instance, and render-affecting metadata invalidates drawing when values change. `TextBlock` captures effective decoration values and cloned pens for each inline scope, resolves their positions against each fragment baseline, and draws decoration strokes after glyph drawing. Baseline and overline use their specified layout paths; unsupported/zero-width slices do not emit strokes. The subsequent [baseline alignment section](baseline-alignment.md) adds automatic-line placement for text and embedded controls, and the [text-effect section](effects233/README.md) adds TextBlock glyph effects with symbol-aware positions. RichTextBox text effects, explicit line-height support, full `TextFormatter`, bidirectional layout, and fallback-font metrics remain open parity work.

## Validation evidence

- Strict `net10.0` source and test builds completed with zero warnings and zero errors.
- Selected test totals: PresentationFramework 2226, Media 65, and Skia 138: **2429 passed**, zero failures/skips. All six new Skia raster cases passed; their assertions measure antialias coverage, stroke bounds and area.
- JIT and Native AOT execution of `DecorationProbe.cs` passed (`inline-list-decoration-metrics: PASS`). The Native AOT publish emitted three `IL2104` assembly warnings; this is not a warning-free AOT result.
- The original decoration-only native probe executable SHA-256 was `e5de67b0530a6a3ca9fa4e2b5f1b51ceb025a8ee3d364634d451d401c1eb17b8`; the subsequent baseline section records the current expanded probe and its hashes.

The evidence establishes the listed builds, test cohorts, and probe behavior. It does not establish full WPF parity or matched-font positional parity across Skia backends.
