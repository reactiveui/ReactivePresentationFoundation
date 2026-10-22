# Line path conversion validation — 22 October 2026

CreateFromGeometry now preserves a line's local endpoints, open/filled figure,
stroked non-smooth segment and separate transform. Four new tests cover affine
copy independence, current point animation without clocks, the primitive context's
base-value transform cloning, null input and degenerate lines. All 51 selected
Linux net10.0 geometry/drawing cases pass with no failures/skips. Product and test
builds have zero warnings/errors; no new suppressions were added.

The scoped declaration comparison for PathGeometry and LineGeometry has zero
missing/extra rows. This checks declared accessible signatures/flags/hierarchy
and parameter names/defaults; most attributes, recursive nullability and runtime
Windows/macOS equivalence are outside its scope. SourceAudit.cs and types.txt
are adjacent; reproduction arguments follow the earlier
[text-run receipt](../text-run-contracts-2026-10-22/README.md).

Direct construction avoids flattening and intermediate contour construction;
no numerical performance-equality claim is made. The tests assert observable
segment structure and data ownership, not just approximate visual equality.
Other primitive conversion, exact geometry bounds and native platform behavior
remain outstanding. See [source and behavior](../../line-path-conversion.md).
