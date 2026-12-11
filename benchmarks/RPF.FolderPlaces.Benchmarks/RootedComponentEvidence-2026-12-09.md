# Rooted first-component candidate: 9 December 2026

This records an uncommitted Unix custom-place candidate. Genuine WPF 11 on the
tested Windows host skipped a missing 255 UTF-16-unit first component and
rejected a 256-unit first component, with and without a later component. The
candidate applies that first-component boundary before resolving later places.
It does not address the separate observed behavior where a missing parent is
skipped before a later invalid child is inspected.

The benchmark compares the previous rooted-drive candidate and the new
candidate on Fedora 45 under WSL. It exercises the real shared resolver and GTK
probe with deterministic callbacks for a 255-unit first component, a 256-unit
first component, and `C:\nonexistent-rpf\child`. Setup verifies the actual
returned paths for the accepted controls. Native chooser and real filesystem
latency are excluded. The 256-unit input changes from acceptance to a required
exception, so its timings compare different work and are not a performance
regression or improvement measurement.

Profiler-free baseline and candidate runs completed on Release .NET 10 and
.NET 11 with BenchmarkDotNet in-process, five warmups and 15 iterations. The
post-profile results below are mean ± BenchmarkDotNet's 99.9% error, in ns;
each run executed all six workloads.

| Runtime | Entry | Input | Baseline | Candidate |
| --- | --- | --- | ---: | ---: |
| .NET 10 | GTK | rooted-255 | 1788.31 ± 29.18 | 1870.34 ± 53.99 |
| .NET 10 | shared | rooted-255 | 37.67 ± 1.50 | 37.46 ± 0.84 |
| .NET 10 | GTK | rooted-256 | 1825.54 ± 34.59 | 12783.60 ± 220.84 |
| .NET 10 | shared | rooted-256 | 36.31 ± 0.40 | 1983.44 ± 23.69 |
| .NET 10 | GTK | rooted-control | 1758.88 ± 31.35 | 1771.06 ± 32.03 |
| .NET 10 | shared | rooted-control | 24.58 ± 0.38 | 27.11 ± 0.35 |
| .NET 11 | GTK | rooted-255 | 1455.20 ± 36.96 | 1422.62 ± 28.73 |
| .NET 11 | shared | rooted-255 | 37.12 ± 0.43 | 36.14 ± 0.24 |
| .NET 11 | GTK | rooted-256 | 1465.70 ± 48.91 | 9625.89 ± 150.62 |
| .NET 11 | shared | rooted-256 | 36.35 ± 1.00 | 1479.68 ± 13.47 |
| .NET 11 | GTK | rooted-control | 1420.32 ± 26.58 | 1406.64 ± 22.13 |
| .NET 11 | shared | rooted-control | 22.14 ± 0.23 | 25.56 ± 0.26 |

The accepted GTK 255-unit intervals on both runtimes, .NET 10 shared 255-unit,
and both GTK ordinary-control intervals overlap; these comparisons are inconclusive. The
ordinary shared-control intervals do not overlap on either runtime. The new
candidate must detect an overlong first component, but the samples did not
isolate the observed cost. A short-suffix fast path is being evaluated.

An isolated alternative skips the first-component length search when the
entire suffix is at most 255 UTF-16 units, then performs the same delimiter
search. Both source-linked variants passed 155 Fedora resolver tests, and
benchmark setup verified accepted shared and GTK results. The initial
profiler-free comparison used the same runtime settings as above. Values are
mean ± 99.9% error in ns; the 256-unit input throws in both variants.

| Runtime | Entry | Input | Current | Fast path |
| --- | --- | --- | ---: | ---: |
| .NET 10 | shared | rooted-255 | 38.15 ± 0.30 | 38.23 ± 0.60 |
| .NET 10 | shared | rooted-256 | 1997.38 ± 25.74 | 2020.02 ± 22.09 |
| .NET 10 | GTK | rooted-control | 1728.50 ± 30.42 | 1864.21 ± 39.49 |
| .NET 10 | shared | rooted-control | 29.12 ± 0.48 | 25.26 ± 0.38 |
| .NET 10 | shared | rooted-nested-long | 44.53 ± 0.41 | 40.28 ± 0.23 |
| .NET 10 | shared | rooted-short | 23.38 ± 0.15 | 22.92 ± 0.16 |
| .NET 11 | shared | rooted-255 | 36.41 ± 0.37 | 36.28 ± 0.30 |
| .NET 11 | shared | rooted-256 | 1507.53 ± 9.53 | 1520.42 ± 13.27 |
| .NET 11 | GTK | rooted-control | 1467.10 ± 38.91 | 1452.31 ± 36.98 |
| .NET 11 | shared | rooted-control | 27.35 ± 0.39 | 23.74 ± 0.24 |
| .NET 11 | shared | rooted-nested-long | 43.93 ± 0.75 | 39.85 ± 0.41 |
| .NET 11 | shared | rooted-short | 21.44 ± 0.21 | 22.07 ± 0.22 |

Both 255-unit and 256-unit pairs overlap on each runtime, as does the .NET 11
GTK control; those comparisons are inconclusive. The remaining intervals do
not overlap. In particular, the .NET 10 GTK control moved opposite to the
shared control. The post-profile repeat below uses the same workloads and
settings; source snapshots and logs are under
`C:/Temp/rpf-component-fast-experiment-20261209` and
`C:/Temp/rpf-component-fast-measure-{current,alternative}-{net10.0,net11.0}-20261209`.

| Runtime | Entry | Input | Current | Fast path |
| --- | --- | --- | ---: | ---: |
| .NET 10 | shared | rooted-255 | 39.23 ± 0.60 | 36.62 ± 0.33 |
| .NET 10 | shared | rooted-256 | 1977.39 ± 10.66 | 1979.39 ± 17.13 |
| .NET 10 | GTK | rooted-control | 1711.16 ± 43.80 | 1757.74 ± 48.07 |
| .NET 10 | shared | rooted-control | 28.08 ± 1.41 | 25.14 ± 0.11 |
| .NET 10 | shared | rooted-nested-long | 43.88 ± 0.33 | 40.76 ± 0.17 |
| .NET 10 | shared | rooted-short | 22.84 ± 0.17 | 23.11 ± 0.19 |
| .NET 11 | shared | rooted-255 | 36.28 ± 0.19 | 35.35 ± 0.38 |
| .NET 11 | shared | rooted-256 | 1495.38 ± 10.24 | 1540.13 ± 13.71 |
| .NET 11 | GTK | rooted-control | 1466.93 ± 28.96 | 1443.41 ± 40.61 |
| .NET 11 | shared | rooted-control | 26.56 ± 0.15 | 23.36 ± 0.26 |
| .NET 11 | shared | rooted-nested-long | 41.48 ± 0.22 | 40.54 ± 0.58 |
| .NET 11 | shared | rooted-short | 21.33 ± 0.15 | 22.12 ± 0.27 |

Both GTK-control pairs, the .NET 10 rejected 256-unit pair, and the .NET 10
short pair overlap, so those comparisons are inconclusive. The ordinary shared
control improves in both repeats. The .NET 11 short control and rejected
256-unit case are slower in the repeat, by approximately 0.79 ns and 44.75 ns
respectively; their intervals do not overlap. The latter already throws in
both variants. The fast path was adopted for its repeated ordinary-control
improvement, with those tradeoffs retained here. This does not resolve the
independent parent-order mismatch. The production source was checked against
the measured alternative. Repeat logs are under
`C:/Temp/rpf-component-fast-repeat-{current,alternative}-{net10.0,net11.0}-20261209`.

Separate 12-second .NET 11 accepted-control captures for these two variants
are under `C:/Temp/rpf-component-fast-traces-20261209`. The shared benchmark
loop accounted for 99.51% self and 99.56% inclusive sample share in the
current version, and 99.55% self and 99.61% inclusive in the alternative;
the reports do not isolate the scan. GTK samples were dominated by worker
waits, finalization and scheduling. The few shared allocation samples in each
trace were runtime or diagnostic setup; the GTK trace sampled probe, queue,
place and action allocations from the adapter. Sampling does not establish
bytes per operation, zero allocation, or a cause for the timing movement.

The retained source snapshots and binaries are under
`C:/Temp/rpf-rooted-scan-experiment-20261209` and
`C:/Temp/rpf-component-bench-{baseline,candidate}-20261209`. Raw traces and
benchmark outputs are kept outside the repository.

Separate 12-second Fedora .NET 11 EventPipe captures are under
`C:/Temp/rpf-component-traces-20261209`. For the candidate's shared 256-unit
rejection, the sample report attributes 56.78% self and 57.00% inclusive
sample share to exception dispatch, and 10.05% self and 67.05% inclusive to
the resolver. The corresponding GTK trace attributes 7.02% self and 7.07%
inclusive to exception dispatch, with worker waits and scheduling prominent.
For the accepted 255-unit shared control, the benchmark loop accounts for
99.52% self and 99.56% inclusive sample share; the scan is not isolated.
These are process sample shares including harness activity, not timings per
operation.

GcVerbose samples attribute `System.ArgumentException` to the shared resolver
and GTK probe on rejection, and `System.SByte[]` to exception dispatch. The
GTK adapter also samples probe and queue allocations. The few shared 255-unit
samples in both versions were attributed to runtime or diagnostic setup.
Sampled bytes are not bytes per operation: the traces run for a fixed duration
and their operation counts differ. These captures do not prove zero
allocations, retained size, or a performance win.
