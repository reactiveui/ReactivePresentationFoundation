# Writable-source cache performance evidence

Windows 11 26300.9974, Intel Core Ultra 9 185H, x64, SDK 11.0.100.
Performance was measured on Windows only.

`CachedBitmapWriteableBenchmarks.UpdateAndFirstRead` constructs a cache, writes
one BGRA32 row through `WriteableBitmap.WritePixels`, and calls the cache's first
`CopyPixels`. Widths are 1 and 64; policies are OnDemand and None. Source and
input/output arrays are reused. Cache construction and source mutation remain
inside the measured operation. No MemoryDiagnoser was used.

Baseline and candidate use the same baseline dependency deployment, replacing
only PresentationCore.dll for the candidate. Release BenchmarkDotNet 0.15.8,
InProcessEmitToolchain, five warmups, fifteen measurements, 200 ms iteration
target, profilers disabled. Values are mean ± BDN 99.9% error in microseconds.
OnDemand is printed as its enum alias Default in raw output.

| Runtime | Width | Policy | Baseline | Candidate |
|---|---:|---|---:|---:|
| .NET 10.0.15 | 1 | OnDemand | 1.490 ± 0.1775 | 1.439 ± 0.2287 |
| .NET 10.0.15 | 64 | OnDemand | 1.634 ± 0.1900 | 1.009 ± 0.1145 |
| .NET 10.0.15 | 1 | None | 11.614 ± 2.9842 | 8.419 ± 2.1083 |
| .NET 10.0.15 | 64 | None | 14.155 ± 1.0208 | 8.004 ± 0.9607 |
| .NET 11 | 1 | OnDemand | 1.072 ± 0.2139 | 1.1981 ± 0.2851 |
| .NET 11 | 64 | OnDemand | 1.041 ± 0.3356 | 0.8304 ± 0.1377 |
| .NET 11 | 1 | None | 5.352 ± 0.2866 | 6.4830 ± 0.8405 |
| .NET 11 | 64 | None | 5.274 ± 1.4835 | 5.1390 ± 0.9165 |

Overlapping intervals are inconclusive. The machine had many concurrent dotnet
processes; scratch harness compilation and a semantic workload also overlapped
part of the .NET 11 pass. These measurements do not establish a reliable
performance win or regression, including the nonoverlapping cases. A quiet-host
rerun is required before a performance keep/revert decision.

An independent 100,000-operation semantic workload per width/policy returned
159 for baseline OnDemand and 160 for candidate OnDemand: baseline reads the
pre-update snapshot while the candidate observes the latest write. None returned
160 on both. Thus the changed workload performs the required newer read rather
than exactly the same semantics as baseline.

Separate EventPipe dotnet-sampled-thread-time CPU and gc-verbose allocation
traces cover baseline/candidate on both runtimes, after timing completed. Across
400,000 operations, nearest-RPF-frame CPU attribution was:

| Runtime | Version | Total samples | RPF inclusive samples | RPF self samples |
|---|---|---:|---:|---:|
| 10 | Baseline | 1491 | 1384 | 214 |
| 10 | Candidate | 985 | 928 | 64 |
| 11 | Baseline | 592 | 543 | 89 |
| 11 | Candidate | 680 | 630 | 89 |

These are sampled stack counts, not elapsed or exact self/inclusive time.
RaiseGraphChanged was the nearest RPF frame for 964/581 samples on .NET 10 and
330/387 on .NET 11 (baseline/candidate). Delegate removal and graph notification
dominate this repeated-cache workload; it is not a rendering steady-state test.

GcVerbose traces contain substantial operation allocations. On .NET 10,
sample-weighted Object[] bytes attributed to Freezable.remove_Changed were
999,889,296 baseline and 1,012,578,632 candidate; Delegate[] through
Freezable.NotifyChanged were 689,712,488 and 694,784,736. Byte[] attributed to
WriteableBitmap.EnsureImageCreated were 135,286,576 and 123,655,208. Snapshot
objects, caches and Freezable dictionaries also remain. Sampling attributes an
allocation tick's weighted bytes to its reported type/nearest stack frame, so
these figures are estimates, not exact object sizes or allocation rates.
Setup and process initialization are present but the 400,000 production
operations dominate. No zero-allocation claim is supported. Alternatives to
remaining event-wiring and snapshot allocations were not measured here.

Raw BDN logs, deployment copies, semantic logs, CPU/GcVerbose nettrace files and
TraceEvent text analyses are outside the repository under
`%TEMP%/writeableperf171`. The initial unsupported cpu-sampling profile invocation
failed; the successful CPU captures use dotnet-sampled-thread-time. This evidence
does not satisfy an exact sampled-time report or a quiet-host keep/revert gate.
