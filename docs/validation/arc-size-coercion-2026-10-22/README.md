# Arc size coercion validation — 22 October 2026

The complete Linux net10.0 product/presentation-test build passes with zero warnings
or errors. All 90 selected geometry/drawing cases pass without failures or skips.
Six new cases check constructor/setter coercion, retained local values, nonempty
dimensions, clearing and replacement. Raw per-class logs and counts accompany
this receipt. No analyzer suppression is added.

The scoped ArcSegment declaration comparison against genuine WPF 10.0.13 has no
missing or extra rows. It excludes most custom attributes, recursive annotations
and runtime behavior; this is not full-type certification. The adjacent C# auditor
uses the argument conventions in the
[text-run receipt](../text-run-contracts-2026-10-22/README.md). Its embedded ordinary
caller is inherited general coverage, not an arc behavior proof.

See [behavior and pinned sources](../../arc-size-coercion.md). Animation-specific
empty-size interpolation, native transformed arcs and complete platform parity
remain unverified. Tests execute RPF on Linux, not native WPF on Windows.
