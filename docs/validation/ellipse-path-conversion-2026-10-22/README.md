# Ellipse path conversion validation — 22 October 2026

CreateFromGeometry now preserves the canonical filled/closed ellipse figure and
one stroked, smooth PolyBezierSegment with twelve controls. Current animated center
and radius values are copied into independent path data, radii use absolute values
and the nonidentity transform remains separate. No public declaration or analyzer
suppression is added.

All 75 selected Linux net10.0 geometry/drawing cases pass without failures/skips,
including seven new cases for all unit control points, flags/grouping, asymmetric,
negative/zero radii, copy isolation and current animated data without clocks.
All 17 selected native Skia cases also pass, including two new full-image fill/clip
comparisons against independently constructed cubic verbs. Every compared pixel
matches. Native path/curve regressions also pass. These are Linux RPF-versus-Skia
comparisons, not native Windows WPF output comparisons. Product/presentation and
Skia test builds have zero warnings/errors; raw logs and counts are adjacent.

The scoped PathGeometry/EllipseGeometry declaration report has zero missing/extra
rows. It checks declared accessible signatures, flags, hierarchy and parameter
names/defaults; most custom attributes, recursive annotations and full-type
certification remain outside scope. Adjacent C# audit/host sources follow argument
conventions in the [text-run receipt](../text-run-contracts-2026-10-22/README.md).

An unchanged library compiled against genuine WPF 10.0.13 references creates and
converts a transformed ellipse, then checks the mutable path, local start,
closed/filled flags, one twelve-point smooth cubic segment and transform.
Its host verifies PresentationCore/WindowsBase identities with explicit RPF
dependency loading in an isolated context. The emitted DLL hash is recorded.
This proves the selected slice, not arbitrary libraries or default-host deployment.

Direct construction avoids intermediate flattened contours, without a numerical
performance-equality claim. General curve bounds, widening, boolean/combined
geometry and full native platform behavior remain outstanding. See
[source and behavior](../../ellipse-path-conversion.md). This is not 100% parity.
