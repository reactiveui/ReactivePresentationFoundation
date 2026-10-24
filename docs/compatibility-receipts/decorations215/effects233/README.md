# TextBlock text-effect rendering

TextBlock now consumes its existing WPF-shaped TextEffects API during glyph formatting and drawing. This section adds C# implementation and tests; it does not change public API declarations or add analyzer suppressions.

## Position and ownership rules

Simple TextBlock.Text uses host effects and starts at character position zero. Complex inline content uses absolute text-container symbol positions: each opening/closing inline edge counts one, each UTF-16 unit counts one, and an embedded UI element contributes one symbol inside its container edges. LineBreak and empty inline elements each consume two positions. The root container contributes no extra edge.

Effects come from the actual text leaf's own non-inherited collection. TextBlock and Span collections do not flow into descendant Runs. Materializing Inlines from simple text therefore changes ownership and position indexing; the new implicit Run does not copy host effects. The implementation maintains an independent source-symbol counter while retaining the existing visible text projection.

Primary evidence is pinned to WPF commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`: [ComplexLine](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Text/ComplexLine.cs), [TextProperties](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Text/TextProperties.cs), [TextPointer symbol contract](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextPointer.cs#L621), and [TextEffectResolver](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextEffectResolver.cs).

## Formatting and drawing

Half-open effect boundaries partition text before measurement and shaping, following [TextStore.SetTextEffectsVector](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/TextFormatting/TextStore.cs#L482). Active effects retain collection order and duplicate identities. The last non-null effect foreground supplies glyph fill. Each effect pushes its transform and then clip in the current drawing coordinates, without adding a glyph-origin translation, following [LineServicesRun.DrawGlyphRun](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/TextFormatting/LineServicesRun.cs#L244).

Effects enclose only glyph drawing. Character/host backgrounds, text decorations and embedded controls remain outside those scopes. Existing baseline alignment and wrapping use the partitioned metrics. Transforms and clips affect painted glyphs rather than layout dimensions; changed shaping boundaries can change advances.

The ordinary empty-effect path avoids allocating partition-edge lists. Adjacent ranges with equal appearance and identical active effect identities coalesce. One capture caches resource snapshots by effect identity. Revision/generation checks reject superseded layout/drawing work. Cleanup counts actual retained pushes, including overrides that throw after committing a push, and restores those scopes before propagating the failure.

## Validation on this Linux machine

- Strict Debug net10.0 PresentationFramework, Skia and affected test builds: zero warnings/errors.
- New deterministic TUnit fixture: **34 passed**, including CP/scopes, UTF-16 counts, empty structures, contextual measurement boundaries, overlaps, zero counts, null collections, wrapping, baseline alignment, live edits, reentry and push/draw failures.
- New Skia fixture: **five pixel-identical comparisons passed** against independently recorded DrawingVisual commands with actual font measurement. Cases exercise ordered foreground/transform/clip scopes, noncommutative transforms, unaffected background, Run CP1/CP4, and clipping at a nonzero glyph origin.
- Final disjoint selected regression cohort: PresentationFramework 1971 + 331 + 19 isolated style cases = **2321**; Media **65**; Skia **143**. Total **2529 passed**, zero failures/skips. The new cases are included in these counts.
- [Exact filters](test-filters.json) and build/test output are retained here. TUnit ran through its executable because the required TUnit MCP endpoint is unavailable in this session.
- A fresh declaration audit against WPF reference version 10.0.13 matches the decoded signatures and flags for TextEffect, TextEffectCollection, its Enumerator, TextEffectResolver, TextEffectTarget, and the TextBlock.TextEffects field/property/accessors. [Scoped comparison](api-comparison.json). Nullable annotations and arbitrary custom attributes are outside this decoder's comparison. The subsequent [annotation section](annotations238/README.md) independently verifies and corrects TextEffect's legacy nullable contract with reference metadata and an unchanged consumer. This is not an audit of the full TextBlock/WPF API.

The standalone [C# probe](EffectProbe.cs) passed JIT and linux-x64 Native AOT execution with marker `text-effects-symbol-scopes: PASS`. It checks ordered retained scopes, foreground precedence, implicit-Run ownership changes, absolute symbol positions and live collection edits. It uses a deterministic backend without native fonts or a window; the separate Skia tests exercise actual raster output. Native AOT publication retains three assembly-level IL2104 warnings (WindowsBase, PresentationCore, PresentationFramework).

- Probe source SHA-256: `f86f01a0546431b3981d983792cf8161cfeca364daae78a901cce0b8e9751040`.
- Native executable SHA-256: `4efda41d288e13b5aae20c707551d64e45f92bf017e407f80f5bc28a84c962f8`.

## Remaining parity work

RichTextBox does not yet consume text effects during rendering. Explicit line-height/stacking behavior, full TextFormatter shaping and bidirectional/font-fallback equivalence remain incomplete. A boundary bisecting a surrogate pair and mixtures of overflowing effect ranges need a Windows runtime oracle; the single-overflow test establishes only the audited unchecked-end case. No complete WPF or general Native AOT parity claim is made.
