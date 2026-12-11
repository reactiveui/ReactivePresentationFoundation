# Rooted parent-order candidate: 9 December 2026

This uncommitted candidate checks literal Unix parent prefixes before reporting
WPF-observed invalid later components. Fedora 45 under WSL was used for the
measurements. The benchmark drives the real shared resolver and GTK probe with
deterministic filesystem callbacks, including a missing first parent, a
missing second parent, existing parents and a valid control. Callback results
are synthetic; actual filesystem and native chooser latency are excluded.
The missing-parent cases change from throwing to skipping, so they measure
different behavior. A long valid two-component control also exercises the
scanner. The table records the post-profile comparison of the preceding
candidate, before the later fast-path experiment. BenchmarkDotNet ran Release
in-process with five warmups and 15 iterations; values are mean ± 99.9% error
in nanoseconds. All ten workloads ran for each version and runtime.

| Runtime | Entry | Input | Previous | Candidate |
| --- | --- | --- | ---: | ---: |
| .NET 10 | shared | long valid | 42.62 ± 0.73 | 49.10 ± 0.76 |
| .NET 10 | GTK | long valid | 1815.50 ± 39.43 | 1875.86 ± 47.51 |
| .NET 10 | shared | control | 26.81 ± 0.86 | 29.00 ± 0.36 |
| .NET 10 | GTK | control | 2125.34 ± 59.50 | 2080.66 ± 37.01 |
| .NET 10 | shared | existing | 2057.53 ± 78.10 | 1723.06 ± 55.82 |
| .NET 10 | GTK | existing | 12998.86 ± 407.03 | 13056.58 ± 158.94 |
| .NET 10 | shared | missing first | 2058.59 ± 45.79 | 44.95 ± 0.94 |
| .NET 10 | GTK | missing first | 13157.17 ± 341.60 | 2139.66 ± 59.63 |
| .NET 10 | shared | missing second | 2160.90 ± 70.98 | 58.45 ± 0.70 |
| .NET 10 | GTK | missing second | 13080.67 ± 357.45 | 2299.52 ± 38.10 |
| .NET 11 | shared | long valid | 38.56 ± 0.47 | 44.90 ± 0.54 |
| .NET 11 | GTK | long valid | 1643.48 ± 57.55 | 1517.18 ± 28.32 |
| .NET 11 | shared | control | 25.32 ± 0.20 | 24.93 ± 0.24 |
| .NET 11 | GTK | control | 1822.61 ± 52.53 | 1843.08 ± 56.04 |
| .NET 11 | shared | existing | 1461.39 ± 12.31 | 1200.70 ± 8.27 |
| .NET 11 | GTK | existing | 9443.48 ± 89.81 | 10075.81 ± 343.63 |
| .NET 11 | shared | missing first | 1465.86 ± 10.08 | 40.90 ± 0.50 |
| .NET 11 | GTK | missing first | 9999.55 ± 311.07 | 1994.34 ± 58.00 |
| .NET 11 | shared | missing second | 1468.44 ± 14.64 | 55.43 ± 0.41 |
| .NET 11 | GTK | missing second | 9892.49 ± 324.17 | 2185.03 ± 35.58 |

The long shared control's intervals do not overlap on either runtime; the
candidate costs about 6 ns more in these runs. The GTK long control's .NET 10
intervals overlap and its comparison is inconclusive. For the short control,
the shared .NET 10 intervals do not overlap; the .NET 11 and both GTK intervals
overlap. Exception and missing-parent cases do not establish equivalent-work
speedups because the sequence of validation, callbacks and errors changed.
Raw benchmark output is outside the repository under `C:\Temp`.

An experimental fast path checks whether the suffix after the first separator
is short enough that no later component can exceed the limit. The post-profile
repeat used the same settings and measured the long valid control as follows:

| Runtime | Entry | Earlier scanner | Fast path |
| --- | --- | ---: | ---: |
| .NET 10 | shared | 48.64 ± 0.65 | 41.04 ± 0.38 |
| .NET 10 | GTK | 1876.66 ± 50.78 | 1800.78 ± 49.07 |
| .NET 11 | shared | 45.37 ± 0.59 | 39.00 ± 0.25 |
| .NET 11 | GTK | 1464.35 ± 21.18 | 1460.96 ± 39.72 |

The shared intervals do not overlap; the GTK intervals overlap on each
runtime, so those GTK comparisons are inconclusive. Earlier five-workload
runs also exercised short and 255-unit controls. The separate long-control
CPU profiles were dominated by GTK waiting and scheduling: `Read` had
8.64% self and 10.24% inclusive before the fast path, and 8.31% self and
9.86% inclusive afterward. Shared CPU attribution was obscured by inlining.
Both shared GCVerbose captures sampled only setup allocations, which is
insufficient to establish zero allocations in the measured operation. GTK
captures sampled per-probe lists, tickets, delegates and probe instances.

Separate 12-second .NET 11 EventPipe captures used the missing-second-parent
case. In the previous shared implementation, exception dispatch accounted for
56.84% sampled self and 57.03% inclusive CPU; the resolver frame had 9.21%
self and 66.24% inclusive. In the candidate shared capture, inlining attributed
99.49% self to the driver, so it does not identify an RPF bottleneck. In the
candidate GTK capture, probe `Read` had 8.13% self and 9.88% inclusive; waiting,
signalling and thread yielding also appeared prominently. These percentages
describe samples from separate runs and are not timing comparisons.

GCVerbose sampled `System.ArgumentException` and exception-dispatch
`System.SByte[]` at the former eager rejection. The candidate sampled
`System.String` allocations from `ResolveRootedDriveParentsCancellable` through
`String.Substring`, and string samples at GTK `ResolveUsablePath`; inlining
left many shared string samples attributed only to the adapter. GTK also
sampled probe objects, lists, tickets and delegates. Sampled byte weights are
not exact bytes per operation and the two versions perform different numbers
of operations. The parent checks currently create prefix strings because the
existing filesystem and injected resolver interfaces take strings. A span
cannot be passed to those interfaces; a `string.Create` replacement would still
create a string. Whether these allocations can be reduced without changing
lookup behavior remains unresolved. The probe allocations include per-dialog
setup and are not rendering or frame-processing measurements. Raw traces and
the one-off trace driver are outside the repository under `C:\Temp`.
