# GeometryGroup emptiness validation — 22 October 2026

IsEmpty now uses child structural queries and early exit rather than flattening.
Six new cases cover null/empty child lists, nested mutation, degenerate line and
ellipse primitives, and a bare figure under a singular group transform. All 82
selected Linux net10.0 geometry/drawing cases pass without failures/skips. Product
and test builds have zero warnings/errors. No new suppression is needed.

The scoped GeometryGroup declaration report has no missing/extra rows. It compares
declared accessible signatures, flags, ancestry and parameter names/defaults, but
excludes most custom attributes and recursive annotations. The separate nullable
annotation audit remains outstanding in this section. Audit sources and types.txt
follow the argument conventions in the earlier
[text-run receipt](../text-run-contracts-2026-10-22/README.md).

Probe.csproj/Program.cs are a standalone C# BCL-only measurement host using isolated
RPF dependency loading. Build outside repository imports, then pass an absolute
PresentationCore output directory. It constructs a group with one default ellipse,
warms 32 calls and measures 256 calls through a bound Func<bool> delegate. Both
binaries return false; measured allocations fall from 10,457,088 bytes to zero.
Elapsed timings are preserved as samples, not a general throughput guarantee.
The baseline output was copied before editing, from local source commit abaa71d3;
binary hashes and the new source hash accompany the receipt. Assembly identity
remains unchanged. These are Linux RPF before/after measurements, not native WPF
measurements or arbitrary-library compatibility certification.

Group curve conversion, transformed arcs, complete annotation/attribute parity and
native platform equivalence remain outstanding. See
[source and behavior](../../geometry-group-empty.md). This does not claim 100% parity.
