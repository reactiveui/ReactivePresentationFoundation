# GeometryGroup nullable contract validation — 22 October 2026

GeometryGroup now declares reference members under nullable-oblivious annotations,
matching genuine WPF 10.0.13. Nullable warnings remain enabled. The scoped before/
after audit covers eight rows: Children property/getter/setter value, both typed
clone returns, both dependency-property fields and the protected factory return.
All eight now match NullableAnnotation.None, with no missing/extra rows.

A nullable-enabled caller assigning null to Children previously failed against RPF
with CS8625 while compiling against WPF. It now compiles against both with warnings
treated as errors and zero diagnostics. The adjacent C# auditor reproduces this
using framework-directory, candidate-assembly-list and WPF-reference-list arguments
as documented in the earlier [receipt](../text-run-contracts-2026-10-22/README.md).
Build the harness outside repository imports.

All 84 selected Linux net10.0 geometry/drawing cases pass without failures/skips,
including two new tests checking runtime NullabilityInfoContext values on the
reference members and clearing/cloning null Children without caller suppression.
The prior 82-case gate also passes. The complete product/test build has zero
warnings/errors. No analyzer suppression or operational algorithm change is added.
Raw per-class logs and the summary accompany this receipt.

This is a declared top-level annotation comparison. It does not compare raw custom
attribute bytes, inherited/recursive annotations, complete native geometry behavior
or arbitrary binary deployment. Group curve conversion and transformed arcs remain
outstanding; this does not claim 100% WPF parity.
