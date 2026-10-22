# Rectangle path conversion validation — 22 October 2026

CreateFromGeometry now preserves canonical square/rounded rectangle path data:
a three-point polyline for square corners, or four cubics and three explicit
lines with a closed figure for rounded corners. The direct builder keeps current
local coordinates and a separate cloned transform, and preserves independent
absolute radius clamps, zero-axis selection and empty rectangles. No new public
API or analyzer suppression is introduced.

All 68 selected Linux net10.0 geometry/drawing cases pass without failures/skips.
Six new cases check structure/control points, negative asymmetric and overlarge
radii, zero-axis rounding selection, copy/mutation isolation and empty rectangles.
The prior 62-case geometry gate also passes. Product and test builds have zero
warnings/errors; raw logs and the count summary accompany this receipt.

The scoped PathGeometry/RectangleGeometry declaration report has zero missing or
extra rows. It covers declared accessible signatures, flags, hierarchy and parameter
names/defaults; most attributes, recursive nullability and full-type certification
remain outside scope. Adjacent C# audit/host sources follow reproduction arguments
in the [text-run receipt](../text-run-contracts-2026-10-22/README.md).

An unchanged library compiled against genuine WPF 10.0.13 references creates a
rounded rectangle, converts it and checks its mutable path, seven-segment layout,
flags, local start point and transform. The runtime host verifies exact
PresentationCore/WindowsBase identities using explicit RPF dependency loading in
an isolated context. The emitted DLL hash is recorded. This proves the selected
dependency slice, not arbitrary prebuilt libraries or default-host deployment.

Direct construction avoids flattening and intermediate contours; no measured
performance equality is claimed. Exact curve bounds, widening, boolean geometry,
other conversion and native Windows/macOS behavior remain outstanding. See
[source and semantics](../../rectangle-path-conversion.md). This is not 100% parity.
