# Path curve presence

`PathFigure.MayHaveCurves()` treats a null `Segments` collection as having no
curves. `PathGeometry.MayHaveCurves()` delegates to each figure, so this remains
true when the figure is queried through a path or nested geometry group. A bare
figure still makes its path structurally nonempty. Polycubic segments need at
least three points and polyquadratic segments need at least two to count as
curved. Scalar arcs and Bezier segments retain their structural classification;
these queries do not flatten or measure geometry.

The implementation follows `PathFigure.MayHaveCurves` and
`PathGeometry.MayHaveCurves` in the pinned WPF v10.0.13 source (commit
`4726a1a94599e1c2aa090f5326e2ca930f016c7d`, PresentationCore/System/Windows/Media).
`PathCurvePresenceTests` covers null collections on mutable and frozen graphs,
collection replacement, empty curve segments, and a later curved figure.

This section does not resolve transformed arc conversion or establish complete
geometry rendering parity.

Validated locally on Linux with the net10.0 target: 13 curve-presence cases and
two path-conversion metadata cases passed. The presentation projects compiled
without warnings or errors; the final test-only build also passed with zero
warnings and errors. Receipts are in
a dated validation record, since removed from the tree and kept in Git history. No Windows runtime oracle was run.
