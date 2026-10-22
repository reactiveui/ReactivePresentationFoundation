# Legacy effect scope validation — 22 October 2026

PushEffect retains the canonical abstract signature and exact obsolete message.
Null inputs become distinct BitmapEffectInput resources; explicit resources retain
identity across recording and DrawingGroup queries. Scopes pair with mixed drawing
state and auto-close. Mutable inputs invalidate their owner and detach on retirement.
Modern WPF no longer renders legacy bitmap effects, so playback preserves pixels
without executing unmanaged effect extension callbacks.

All 193 selected Linux net10.0 cases pass: 69 presentation and 124 Skia cases.
Both project builds pass with zero warnings/errors. Raw per-class logs, counts and
build receipts accompany this file. New tests cover obsolete metadata, normalization,
query identity, lifecycle/thread ordering, mutation/retirement and unchanged pixels
for direct and Drawing resource playback. Existing state, brush, cache, image,
viewport/video and retained geometry regressions also pass.

The [declared symbol report](declared-surface.json) now has three missing
DrawingContext operations and zero extra rows. The same ordinary source caller
compiles against RPF and WPF 10.0.13 references. The adjacent C# auditor accepts
framework references, candidate paths, WPF reference paths and type names as four
arguments; build it outside repository imports. This checks declared accessible
signatures, hierarchy and flags, parameter names/defaults and explicit interfaces.
Most attributes, recursive annotations, physical assembly identity and runtime
equivalence are outside that report; focused tests check the obsolete metadata.

Full WPF parity remains incomplete. DrawingVisual hierarchy/hit-test differences,
conservative complex ink bounds, glyph runs, guidelines and opacity masks remain
separate work. Native Windows/macOS and hardware GPU behavior are not certified by
these Linux CPU raster tests. See [behavior and pinned sources](../../legacy-effect-scopes.md).
