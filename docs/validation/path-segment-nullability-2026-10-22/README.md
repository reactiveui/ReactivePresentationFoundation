# Path segment annotation validation — 22 October 2026

All 51 checked top-level reference annotations now match genuine WPF 10.0.13 across
PathSegment, ArcSegment, BezierSegment, QuadraticBezierSegment, LineSegment,
PolyLineSegment, PolyBezierSegment and PolyQuadraticBezierSegment. File-scoped
nullable-oblivious annotations preserve WPF declarations; nullable warnings remain
enabled. No analyzer suppression or operational algorithm change is added.

The adjacent C# auditor checks declared accessible reference fields/properties,
returns and parameters. Before correction, a nullable-enabled caller clearing all
three poly-segment Points properties fails with three CS8625 diagnostics against
RPF and compiles against WPF. After correction it compiles against both with
warnings treated as errors and no diagnostics. The before/after reports retain
the exact compared rows. Build the auditor outside repository imports; arguments
are framework reference directory, candidate assembly-path list and genuine WPF
reference assembly-path list, as in earlier validation receipts.

The complete Linux net10.0 product/presentation-test build has zero warnings/errors.
All 109 selected geometry/drawing cases pass without failures/skips, including nine
new cases inspecting runtime nullable metadata and null-accepting ordinary callers.
Raw logs and counts accompany this receipt.

This comparison excludes raw custom-attribute bytes, recursive/inherited nullable
annotations and unrelated type declarations. It does not certify full segment,
geometry or native platform equivalence. Transformed arc/group conversion remains
outstanding; these Linux tests do not execute native Windows WPF.
