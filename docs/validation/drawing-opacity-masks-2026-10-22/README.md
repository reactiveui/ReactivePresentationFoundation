# Drawing opacity mask validation — 22 October 2026

The canonical abstract PushOpacityMask slot now records live brush scopes and
converts them to DrawingGroup resources. Null masks preserve pairing without a
layer; nonnull masks compose enclosed pixels once and apply brush alpha through
DstIn. Bounds and point hits remain geometric. Relative brush bounds exclude outer
state and a group's own clip/transform, while including enclosed state.
See [behavior and limits](../../drawing-opacity-masks.md).

All 211 selected Linux net10.0 tests pass: 74 presentation and 137 Skia cases.
Product and test builds pass with zero warnings/errors. Counts, per-class raw logs
and successful build receipts accompany this file. New cases cover canonical
metadata, null pairing/auto-close, thread ordering, resource identity/retirement,
live range bounds, nested group opacity, sibling restoration, relative gradients
under outer and own-group clips, direct/query equivalence, alpha mutation,
bitmap/vector tile masks, recursion rejection, nesting limits and exception cleanup.
Filtered tile samples are taken within the fully opaque/transparent texels.
Existing drawing, brush, image, cache, viewport/video and ink regressions pass.
Former mask-rejection cases now exercise unsupported nonempty guidelines.

The [declared symbol report](declared-surface.json) has two missing DrawingContext
operations and zero extra declared rows. The same embedded ordinary source caller
compiles against RPF and WPF 10.0.13 references. The adjacent C# auditor accepts
framework references, candidate paths, WPF reference paths and type names as four
arguments; build outside repository imports. It compares declared accessible
signatures, hierarchy/flags, parameter names/defaults and explicit interfaces.
Most attributes, recursive annotations, physical assembly identity and native
runtime equivalence remain outside this gate. Frozen inventory totals are unchanged.

Full WPF parity remains incomplete. Glyph/font foundations and guideline coverage
and sampling remain outstanding. Existing DrawingVisual hierarchy/hit-test
differences, conservative complex bounds and brush rasterization limits still
apply. Native Windows/macOS and hardware GPU behavior are not certified by this
Linux CPU raster gate. [Guideline research](../../drawing-guideline-prerequisites.md)
records why widened outlines and unchanged brush/image sampling are prerequisites.
