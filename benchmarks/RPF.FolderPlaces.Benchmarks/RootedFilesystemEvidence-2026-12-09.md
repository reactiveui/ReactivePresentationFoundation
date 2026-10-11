# Rooted parent filesystem allocation candidate: 9 December 2026

This records an uncommitted candidate measured on 9–10 December 2026 on Fedora
45 under WSL. The workload
uses real temporary Unix directories with literal colon and backslash names,
the captured directory, the shared cancellable resolver and the production
GTK worker. It covers a missing first parent, a missing second parent, existing
parents and a valid control; setup checks returned paths, order and expected
errors. Fixture construction and deletion are outside the measured operation.
This is not a Windows-drive-to-Unix-mount mapping or a native chooser timing.

The earlier implementation creates a relative prefix string before joining it
to the captured directory. The candidate joins the original path span directly
to that directory for the default Unix lookup. Injected callbacks and fallback
paths retain the prefix string because they accept and observe that string.
On .NET 11, a warmed thread-local check of 100,000 shared missing-second-parent
operations recorded 42,401,288 bytes before and 31,201,288 after, including a
small fixed measurement cost. The restored-selection candidate recorded the
same 31,201,288 bytes. This is a regression check, not an allocation trace or
a claim about GTK's worker thread.

Separate 12-second .NET 11 EventPipe CPU and GCVerbose captures exercised the
same missing-second-parent fixture. The prior shared trace attributed sampled
strings to `ResolveRootedDriveParentsCancellable` through `String.Substring`,
and the GTK trace attributed sampled strings to `RootedDriveParentsExist` through
the same call. The candidate instead sampled joined strings at the respective
`RootedDriveParentExists` methods. Inlining hides some allocation call sites;
sampling weights are not exact per-operation byte counts. Joined paths and
filesystem resolution still allocate, and GTK also sampled probe objects,
lists, tickets and delegates. Those are dialog preflight allocations, not
rendering or frame-processing measurements.

The shared CPU sample was dominated by filesystem `Stat`: 94.47% self and
inclusive before the change, and 94.05% self and inclusive after. GTK samples
also showed `Stat`, waiting and thread yielding. The captures are separate and
do not establish timing differences. Raw traces and the one-off trace driver
are outside the repository under `C:\Temp`.

After profiling, BenchmarkDotNet ran all eight workloads in-process in Release
with five warmups and 15 iterations per runtime and version. The table gives
mean ± 99.9% error in nanoseconds:

| Runtime | Entry | Input | Previous | Candidate |
| --- | --- | --- | ---: | ---: |
| .NET 10 | shared | control | 969.8 ± 7.57 | 966.1 ± 16.36 |
| .NET 10 | GTK | control | 6711.5 ± 144.57 | 6606.2 ± 57.94 |
| .NET 10 | shared | existing | 4356.6 ± 150.65 | 4299.3 ± 126.18 |
| .NET 10 | GTK | existing | 19254.0 ± 379.33 | 18705.0 ± 135.47 |
| .NET 10 | shared | missing first | 783.7 ± 8.50 | 721.9 ± 7.86 |
| .NET 10 | GTK | missing first | 6260.3 ± 86.32 | 6195.4 ± 107.89 |
| .NET 10 | shared | missing second | 1805.6 ± 8.93 | 1644.3 ± 19.65 |
| .NET 10 | GTK | missing second | 8374.1 ± 614.38 | 8264.6 ± 246.87 |
| .NET 11 | shared | control | 781.0 ± 3.11 | 821.8 ± 7.05 |
| .NET 11 | GTK | control | 5714.9 ± 108.38 | 5734.4 ± 75.48 |
| .NET 11 | shared | existing | 3126.8 ± 21.31 | 3072.2 ± 29.15 |
| .NET 11 | GTK | existing | 15353.0 ± 496.29 | 15814.5 ± 528.91 |
| .NET 11 | shared | missing first | 693.1 ± 5.92 | 716.2 ± 11.99 |
| .NET 11 | GTK | missing first | 5524.2 ± 98.97 | 5723.9 ± 105.71 |
| .NET 11 | shared | missing second | 1477.6 ± 8.77 | 1534.0 ± 13.93 |
| .NET 11 | GTK | missing second | 7598.7 ± 153.11 | 7740.6 ± 127.05 |

On .NET 10 the shared missing-parent and GTK existing-parent intervals do not
overlap; the GTK missing-parent and valid-control intervals overlap. On .NET 11 the shared control and missing
cases were slower with non-overlapping intervals, including the control that
does not execute the changed parent lookup. A reversed-order .NET 11 repeat
also showed non-overlapping shared intervals: control 806.6 ± 6.20 versus
824.1 ± 10.78 ns, missing first 700.5 ± 4.33 versus 731.1 ± 6.22 ns, and
missing second 1513.5 ± 7.28 versus 1540.2 ± 15.35 ns. The GTK control
intervals overlapped; missing-second measured 8074.7 ± 85.66 versus
7688.6 ± 213.26 ns. Restoring the earlier common-path delegate selection gave
803.9 ± 5.65 ns for control and 1539.8 ± 9.31 ns for missing second in a
subsequent .NET 11 run; its corresponding baseline measured 828.8 ± 2.92 and
1561.9 ± 17.35 ns. The latter intervals overlap. The immediately following
earlier candidate measured 833.2 ± 7.22 and 1527.1 ± 10.35 ns, showing
run-to-run variation even for the unchanged control. The restored-selection
candidate's .NET 11 CPU trace again attributed 94.28% self and 94.30%
inclusive samples to `Stat`; GCVerbose sampled joined strings at the parent
lookup. The corresponding .NET 10 comparison measured control at 990.1 ±
10.85 versus 990.2 ± 19.51 ns and missing second at 1810.9 ± 17.21 versus
1650.4 ± 37.10 ns. The .NET 10 control intervals overlap; the missing-second
intervals do not. Overlapping results are inconclusive; separate runs and
real filesystem timing limit attribution.
