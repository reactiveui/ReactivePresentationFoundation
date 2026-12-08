# Wayland configure dispatch measurements

This workload sends one or eight configure sequences through the scripted
compositor and the real Wayland connection, then synchronizes acknowledgements.
Each sequence either includes a toplevel proposal or contains only a surface
configure. It includes socket round trips, scripted-compositor work and their
allocations, so the results do not isolate the RPF handler.

On Fedora 45 under WSL, BenchmarkDotNet 0.15.8 measured the unchanged handler
with the in-process toolchain and .NET 11.0.0 in Release on 8 December 2026:

| Sequences | Toplevel proposal | Mean | Error (99.9% confidence) |
|---:|:---:|---:|---:|
| 1 | no | 89.26 µs | 1.164 µs |
| 1 | yes | 84.82 µs | 1.138 µs |
| 8 | no | 73.39 µs | 1.445 µs |
| 8 | yes | 77.87 µs | 1.044 µs |

The same unchanged workload on .NET 10.0.15 produced these whole-batch times:

| Sequences | Toplevel proposal | Mean | Error (99.9% confidence) |
|---:|:---:|---:|---:|
| 1 | no | 89.64 µs | 1.358 µs |
| 1 | yes | 85.01 µs | 0.915 µs |
| 8 | no | 81.84 µs | 1.377 µs |
| 8 | yes | 83.74 µs | 1.675 µs |

These are whole-batch times, not per-sequence timings. The run could not raise
process priority. A later .NET 11 run in the same WSL session measured the
unchanged and candidate implementations as follows:

| Sequences | Proposal | Unchanged mean ± error | Candidate mean ± error |
|---:|:---:|---:|---:|
| 1 | no | 89.30 ± 1.765 µs | 94.78 ± 1.837 µs |
| 1 | yes | 85.95 ± 0.678 µs | 89.43 ± 1.525 µs |
| 8 | no | 74.11 ± 1.403 µs | 77.17 ± 1.542 µs |
| 8 | yes | 78.86 ± 1.530 µs | 82.90 ± 1.556 µs |

The candidate was measured first. Each result includes the transport and test
harness, so these numbers do not identify the cause of the differences. On
.NET 10.0.15, the same-session comparison measured the unchanged build first:

| Sequences | Proposal | Unchanged mean ± error | Candidate mean ± error |
|---:|:---:|---:|---:|
| 1 | no | 94.94 ± 1.897 µs | 91.28 ± 1.176 µs |
| 1 | yes | 87.36 ± 1.286 µs | 87.67 ± 1.048 µs |
| 8 | no | 81.84 ± 0.916 µs | 82.48 ± 1.139 µs |
| 8 | yes | 78.51 ± 1.257 µs | 82.66 ± 1.611 µs |

The overlapping error intervals are inconclusive. The other cases do not
identify a handler-specific change. A repeat remains open.

Separate .NET 11 EventPipe sampled-thread-time traces of 100,000 eight-event
surface-only batches found `WaylandConnection.Roundtrip` at 18.08% inclusive /
10.66% exclusive in the unchanged run and 18.03% / 10.56% in the candidate.
Socket waits were also prominent; these are sampled thread-time figures, not
CPU-only measurements. CPU-only Linux collection requires privileges not
currently available in this Fedora session.

GcVerbose allocation samples for the same workload were dominated by byte
arrays attributed to the scripted compositor, transport and `WireWriter`, as
well as callbacks and dictionaries from `WlDisplay.Sync`. No sampled allocation
was attributed directly to `OnSurfaceConfigured` in either run; this is not a
proof of zero allocations. Raw traces are currently in Fedora's temporary
storage and may be lost when WSL stops; their Windows copies were removed when
C: ran critically low on space. .NET 10 trace collection and analysis remain
open.

The later restore-sizing workload interleaves application requests, overwritten
proposals, maximize and an unspecified restore. Both ends of its scripted TCP
connection disable batching to avoid measuring delayed acknowledgements. On
Fedora 45 WSL, Release BenchmarkDotNet in-process runs reported the following
whole-batch means and 99.9% confidence errors:

| Runtime | Transitions | Before | Candidate |
|---|---:|---:|---:|
| .NET 10.0.15 | 1 | 377.6 ± 5.62 µs | 385.5 ± 6.49 µs |
| .NET 10.0.15 | 8 | 3,055.4 ± 60.61 µs | 3,058.7 ± 60.23 µs |
| .NET 11.0.0 | 1 | 375.4 ± 4.04 µs | 378.0 ± 4.29 µs |
| .NET 11.0.0 | 8 | 3,045.8 ± 58.21 µs | 3,050.3 ± 55.32 µs |

The intervals overlap, so this comparison is inconclusive. Transport and
scripted-compositor costs are included. These measurements were collected
before pulling the later upstream analyzer and package updates.

Separate .NET 11 sampled-thread-time traces of the restore workload include
BenchmarkDotNet setup and synchronization. `WaylandConnection.Roundtrip`
accounted for 14.15% inclusive / 9.10% exclusive before and 13.55% / 8.46%
with the candidate. Socket and thread waits were prominent; these figures are
not CPU-only measurements. In GcVerbose samples, byte arrays were attributed
to the scripted compositor, benchmark adapter and `WireWriter`, while
dictionary entries and integer arrays were attributed to `Roundtrip`.
The sampled allocation bytes include sampling intervals and are not exact
object sizes or a zero-allocation proof. The .NET 10 traces similarly attributed
sampled byte arrays to the scripted transport and `WireWriter`; `Roundtrip`
accounted for 13.35% inclusive / 8.31% exclusive before and 13.36% / 8.48%
after. Its report had unresolved symbols. Raw traces are retained outside the
repository at `C:/Temp/rpf-restore-traces-1208`. Separate dotTrace CPU-sampling
snapshots were also collected before and after on both runtimes, but have not
yet been inspected for self and inclusive CPU time. Tests were rerun after the
upstream package update; the timing and traces still reflect the earlier
package versions.

An experiment replacing the axis delegates with direct calls was not retained.
On the same restore workload with the updated package settings, .NET 11
measured 378.6 ± 6.48 µs before and 377.6 ± 5.58 µs after for one transition,
and 3,015.4 ± 57.58 µs before and 3,029.1 ± 34.69 µs after for eight. The
intervals overlap. A warmed client-thread allocation counter reported roughly
27.2 KB per transition in both cases, including transport and harness work;
GcVerbose samples did not establish delegate allocation. These results do not
prove that the path allocates nothing or establish a performance improvement.
