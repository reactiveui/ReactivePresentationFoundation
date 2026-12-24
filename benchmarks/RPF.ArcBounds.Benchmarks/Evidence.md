# Arc bounds angle precision evidence

Windows 11 x64 10.0.26300.9974, Intel Core Ultra 9 185H; SDK 11.0.100;
.NET 10.0.15 and 11.0.0, Release, default workstation GC. Collected 24 December 2026.
The baseline is the unchanged saved `rpf-grid210/baseline-net{10,11}.0` closure.
Candidate replaces only PresentationCore.dll with the current Release build containing
GetSignedAngle. Both use identical benchmark executables and input setup.

`ArcBoundsBenchmarks.Bounds` calls public PathGeometry.Bounds on 1 or 32 figures,
each containing the undersized (2,1) ellipse from (-2,1) to (7,4). Every invocation
converts the arcs and calculates cubic extrema; the implementation does not cache bounds.
Setup and path construction are outside the measured operation.

BenchmarkDotNet 0.15.8 InProcessEmitToolchain, 5 warmups, 15 measured iterations,
one launch per case. Baseline and candidate ran sequentially on the same machine,
with profilers off and the other agent's measurement window completed first.
Errors below are BDN 99.9% confidence interval half widths.

| Runtime | Arcs | Baseline mean ± error | Candidate mean ± error |
| --- | ---: | ---: | ---: |
| net10.0 | 1 | 671.4 ± 32.89 ns | 655.6 ± 23.31 ns |
| net10.0 | 32 | 17.8978 ± 0.55420 us | 18.2815 ± 1.13180 us |
| net11.0 | 1 | 609.4 ± 32.54 ns | 631.6 ± 12.39 ns |
| net11.0 | 32 | 16.3146 ± 0.54311 us | 16.5163 ± 0.14516 us |

All comparisons overlap and are inconclusive. These measurements establish no timing
win or regression. One launch limits isolation from process-level effects.

Separate EventPipe captures execute one million Bounds calls with 32 arcs per call.
The installed dotnet-trace 10 Windows profile `dotnet-sampled-thread-time` enables
Microsoft-DotNETCore-SampleProfiler; `cpu-sampling` is Linux-only in that tool version.
Median same-thread sample interval was approximately 2 ms. The following are sampled
time estimates, not benchmark timings. Inclusive includes stacks with PathGeometry.Bounds,
PathGeometryBounds or ArcBezierConversion; self requires the leaf frame to be in that group.

| Runtime / variant | Total samples | Inclusive samples / estimated time | Self samples / estimated time |
| --- | ---: | ---: | ---: |
| net10 baseline | 8399 | 6289 / 12.577 s | 1956 / 3.912 s |
| net10 candidate | 8388 | 6266 / 12.531 s | 2128 / 4.256 s |
| net11 baseline | 7946 | 5884 / 11.768 s | 1804 / 3.608 s |
| net11 candidate | 7993 | 5836 / 11.671 s | 1779 / 3.558 s |

Separate `gc-verbose` traces captured sampled allocation bytes of 1,711,320 for each
net10 process and 1,621,536 for each net11 process. No sampled allocation stack contained
the Bounds/conversion operation group above. Samples belonged to startup, metadata and
fixture construction (strings, reflection arrays, dictionary entries, Freezable tracking,
and ArcSegment construction). Sampled bytes are allocation estimates rather than object
sizes. These traces support no observed operation allocation over 32 million arc
conversions per process; sampling does not prove absolute zero allocations. No retained
heap claim is made. No MemoryDiagnoser was used.

Raw results, traces, the isolated harness and trace reader remain outside the repository
at `%TEMP%/rpf-arc208`. `analysis.txt` records sample counts, interval estimates, allocated
types and bytes; `*-results/results/*-report-github.md` contains BDN reports.
Linux/macOS timing and allocation behavior were not measured here. Functional verification
of the angle correction is tracked separately by the parent task.
