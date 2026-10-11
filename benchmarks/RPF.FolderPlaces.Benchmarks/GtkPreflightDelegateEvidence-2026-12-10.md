# GTK preflight cancellation callback: 10 December 2026

This records an uncommitted candidate measured on Fedora 45 under WSL. The
production GTK preflight worker resolves zero, one, four or sixteen existing
places, as well as sixteen injected lookups. The affected rooted-filesystem
suite also covers missing and existing literal parents and a valid control.
Setup and cleanup create and remove the fixture directory outside the timed
operation; every measured probe checks its returned paths and ordering.
The GTK dialog currently constructs one probe per custom place, so the
sixteen-place workload is an amplification fixture rather than its usual
entry path. A single rooted place can still require multiple parent lookups;
the rooted-filesystem cases cover that path.

The previous implementation creates a bound `Func<bool>` for each default
filesystem lookup. The candidate creates one on the first such lookup and
keeps it in the current worker read; it is neither static nor retained by the
probe after the read. Injected lookups and empty probes do not create it. A
per-instance field alternative was rejected because a warmed caller-thread
check measured eight additional bytes per empty probe. The worker-local version
matched the previous empty-probe check: 16,801,288 bytes for 100,000 probes,
including a small fixed measurement cost.

A separate warmed regression check measured the GTK worker's allocation
counter between descriptor callbacks surrounding sixteen real directory
lookups. It used an injected descriptor resolver that returns each path, but
left filesystem lookup and the production worker in place. Across 1,000
probes, the previous implementation allocated 1,192,240 bytes on that worker
and the candidate allocated 352,120 bytes. Setup, the first descriptor and
the final lookup are outside that interval; the counts include other worker
allocations and are not a claim of zero allocations.

Separate twelve-second .NET 11 EventPipe CPU and GCVerbose captures used the
sixteen-place default-resolver workload. The previous trace sampled
`System.Func<bool>` at `GtkFolderCustomPlacesProbe.ResolveUsablePath` and
`ResolveDirectorySafely`; the candidate sampled it at `Read`, consistent with
the one worker-local callback. Other sampled types include place snapshots,
lists, arrays and known-folder resolver closures. Sampling weights are not
exact bytes per operation, and call-site attribution can be affected by
inlining. In the baseline CPU sample, `Stat` accounted for 16.66% self and
inclusive time; the candidate sample attributed 17.52% self and inclusive to
`Stat`. Waiting and scheduling also dominated both profiles. These profiles
are separate from timing and cannot establish a timing difference.

The profiler-free Release comparison used BenchmarkDotNet in-process with five
warmups and 15 iterations. Each version ran all 13 workloads per runtime. The
table gives mean ± 99.9% error in nanoseconds; `many` means sixteen places.

| Runtime | Workload | Previous | Worker-local |
| --- | --- | ---: | ---: |
| .NET 10 | empty | 47.61 ± 0.55 | 47.65 ± 0.45 |
| .NET 10 | one | 4010.08 ± 87.94 | 3993.72 ± 140.69 |
| .NET 10 | four | 10388.81 ± 150.20 | 10298.83 ± 360.92 |
| .NET 10 | many | 28311.82 ± 251.71 | 27868.56 ± 414.37 |
| .NET 10 | injected | 6639.28 ± 67.10 | 6755.35 ± 152.08 |
| .NET 11 | empty | 45.09 ± 0.43 | 43.71 ± 0.48 |
| .NET 11 | one | 3807.50 ± 74.26 | 3788.74 ± 165.42 |
| .NET 11 | four | 9045.80 ± 70.66 | 8856.38 ± 141.81 |
| .NET 11 | many | 24934.57 ± 189.38 | 23641.10 ± 231.68 |
| .NET 11 | injected | 6137.80 ± 76.18 | 6479.99 ± 178.78 |

All .NET 10 intervals overlap. The .NET 11 one- and four-place intervals
overlap; the empty, many and injected intervals do not. In a reversed-order
.NET 11 repeat, injected measured 6440 ± 176 versus 6105 ± 188 ns, with
overlapping intervals; many measured 25124 ± 219 versus 23999 ± 286 ns.
This repeat did not reproduce the initial injected slowdown. The unchanged
shared filesystem controls also varied across runs, limiting attribution.
The complete affected rooted-filesystem suite measured:

| Runtime | Entry | Input | Previous | Worker-local |
| --- | --- | --- | ---: | ---: |
| .NET 10 | shared | control | 1000.4 ± 66.28 | 1017.4 ± 13.83 |
| .NET 10 | GTK | control | 6723.9 ± 75.48 | 6611.3 ± 88.91 |
| .NET 10 | shared | existing | 3860.0 ± 275.50 | 4155.0 ± 33.02 |
| .NET 10 | GTK | existing | 19197.8 ± 264.87 | 18871.8 ± 421.95 |
| .NET 10 | shared | missing first | 688.7 ± 57.03 | 757.6 ± 7.84 |
| .NET 10 | GTK | missing first | 6276.2 ± 74.53 | 6303.3 ± 73.64 |
| .NET 10 | shared | missing second | 1901.2 ± 11.62 | 1720.6 ± 12.11 |
| .NET 10 | GTK | missing second | 8423.3 ± 215.71 | 7917.8 ± 205.68 |
| .NET 11 | shared | control | 859.7 ± 8.41 | 821.0 ± 7.60 |
| .NET 11 | GTK | control | 6058.6 ± 61.37 | 6079.2 ± 124.44 |
| .NET 11 | shared | existing | 3074.9 ± 26.87 | 3048.6 ± 12.94 |
| .NET 11 | GTK | existing | 16427.4 ± 476.65 | 14204.4 ± 659.29 |
| .NET 11 | shared | missing first | 699.0 ± 3.79 | 691.2 ± 6.44 |
| .NET 11 | GTK | missing first | 5849.2 ± 54.77 | 5323.8 ± 160.93 |
| .NET 11 | shared | missing second | 1504.1 ± 28.20 | 1531.3 ± 9.34 |
| .NET 11 | GTK | missing second | 7728.5 ± 215.43 | 7037.4 ± 252.34 |

Several intervals do not overlap even for the unchanged shared implementation,
so those results demonstrate run-to-run variability rather than an effect of
the GTK change. In the reversed-order .NET 11 repeat, the GTK control,
existing-parent and missing-second-parent intervals all overlapped. Raw
traces, driver and benchmark output are outside the repository under `C:\Temp`.

For a more representative single rooted place with two actual parent checks,
a warmed worker-thread check around that one place recorded 448,120 bytes
before and 392,000 bytes after across 1,000 probes. It used a marker descriptor
after the measured place and an injected descriptor resolver; the filesystem
lookups remained real. The 12-second single-place GCVerbose captures sampled
other probe and path allocations but did not individually attribute the small
cancellation delegates, so they do not prove their absence. CPU profiles were
dominated by scheduling and filesystem work. A subsequent profiler-free
comparison used seven verified scenarios on each runtime and version:

| Runtime | Workload | Previous | Worker-local |
| --- | --- | ---: | ---: |
| .NET 10 | empty | 47.65 ± 0.73 | 45.37 ± 2.59 |
| .NET 10 | one | 3827.16 ± 112.08 | 3937.64 ± 78.02 |
| .NET 10 | four | 10173.35 ± 185.34 | 10320.01 ± 181.55 |
| .NET 10 | many | 27883.17 ± 358.07 | 28059.46 ± 298.90 |
| .NET 10 | injected | 6484.73 ± 105.78 | 6582.75 ± 97.24 |
| .NET 10 | rooted existing | 19068.95 ± 245.96 | 19070.58 ± 598.43 |
| .NET 10 | rooted missing | 6441.93 ± 55.43 | 6496.88 ± 104.47 |
| .NET 11 | empty | 46.82 ± 0.49 | 48.03 ± 0.66 |
| .NET 11 | one | 3928.44 ± 153.37 | 3962.90 ± 140.42 |
| .NET 11 | four | 9252.42 ± 226.95 | 8982.04 ± 111.89 |
| .NET 11 | many | 24441.11 ± 242.82 | 24491.45 ± 249.10 |
| .NET 11 | injected | 6609.50 ± 223.44 | 6428.67 ± 367.87 |
| .NET 11 | rooted existing | 17002.16 ± 869.69 | 16302.03 ± 538.63 |
| .NET 11 | rooted missing | 5945.74 ± 164.41 | 5932.66 ± 162.02 |

All .NET 10 intervals overlap, as do all .NET 11 intervals except empty.
The earlier .NET 11 empty comparison moved in the opposite direction with
non-overlapping intervals, so the empty timing difference remains unresolved.
The rooted single-place timing comparisons are inconclusive. Neither the
worker-thread check nor the sampled trace measures a complete native dialog.
