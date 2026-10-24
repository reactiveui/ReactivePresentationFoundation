# Inline.BaselineAlignment property and automatic line layout

Added the WPF public static readonly dependency-property field and public enum property on Inline. Registration uses Inline ownership, Baseline as the default, AffectsParentMeasure metadata without inheritance, and validation accepting exactly the eight defined alignments.

Reference: [pinned WPF Inline.cs](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/Inline.cs).

On this Linux machine, strict net10.0 PresentationFramework and Presentation test builds passed with zero warnings/errors. All 14 TextBlockBaselineAlignmentPropertyTests cases passed, with zero failures/skips. Cases verify owner/type/default/metadata, every valid value, rejection of four invalid values without changing existing state, and independent nested values.

TextBlock now resolves the nearest explicitly supplied inline alignment, including a Baseline value that resets an enclosing span. The dependency property remains non-inherited; this is formatting-scope lookup. Local values, styles, current values and binding expressions retain their source identity even when their effective value equals the metadata default. An equal-value change that establishes or removes a scope invalidates retained layout, while a repeated unchanged scope preserves it.

Automatic-height lines apply all eight alignment paths from [TextStore.AdjustRunsVerticalOffset](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/TextFormatting/TextStore.cs#L1921). Baseline-aligned fragments establish the reference ascent/descent; Top/TextTop fragments can extend the reference bottom. Center, subscript and superscript positions preserve WPF's integer division in 300 ideal units per DIP. The final ascent/descent includes displaced fragments. Glyphs, backgrounds, decorations and embedded visual islands share those positions. Equal effective alignment still permits adjacent shaping ranges to coalesce. Default-only and empty lines retain their existing metric path.

The new zero-baseline cases also exposed and fixed first-measure publication: an initial computed baseline of zero must be coerced into effective storage instead of remaining NaN.

## Local validation

- Strict Debug net10.0 WindowsBase, PresentationCore, PresentationFramework, Skia and affected test builds: zero warnings/errors.
- 47 new layout cases passed, including all alignments, absent baseline anchors, tall Top runs, nested scopes, finite/NaN embedded baselines, wrapping, source resets, integer truncation and callback reentry. The existing 14 property cases also passed.
- Final selected regression cohort: PresentationFramework 1971 + 297 + 19 isolated style cases = 2287; Media 65; Skia 138. Total **2490 passed**, zero failures/skips. The 47 new cases are included in 297, not added again.
- The updated [C# probe](DecorationProbe.cs) passed JIT and linux-x64 Native AOT execution, checking superscript origins/height, current-value reset/clear and first measured zero baseline. Its deterministic backend does not exercise native font selection or a window.
- Native AOT publication emitted three assembly-level IL2104 warnings (WindowsBase, PresentationCore, PresentationFramework). It is not a warning-free or general AOT parity claim.
- Probe source SHA-256: `83588ee90b0067820df23090cca90a0e3f6019e794ee5f14ac95c11a07032d86`.
- Native executable SHA-256: `19777dd2dd4cdf8d9d27bb4b532c706eb975221c6268814f6736d05cf2417d4a`.

Build/test/probe output is retained under [baseline228/](baseline228/). Tests run through the TUnit executable because the required TUnit MCP is not exposed in this session.

This validates WPF-derived automatic-line positioning over RPF's existing portable metrics. Explicit LineHeight/LineStackingStrategy, full TextFormatter/font fallback/bidirectional behavior, editor snapshot preservation of this new property, and a matched Windows runtime oracle remain unverified or incomplete. Full WPF parity remains open.
