# Shell namespace guard: 9 December 2026

This measures an uncommitted correction to the preceding colon-prefix
candidate. WPF 11 passed two `::{GUID}` Shell items to a fake dialog; the
before version incorrectly threw for the spelling, while the after version
passes it to the existing resolver. This does not implement Windows virtual
Shell items on Unix. The benchmark supplies deterministic resolver callbacks,
uses one place and excludes actual native chooser and filesystem latency.

Windows x64, Release, BenchmarkDotNet in-process, five warmups and 15 measured
iterations, profiling off, on .NET 10.0.15 and .NET 11.0.0. Values are mean ±
99.9% error, in ns. The namespace case changes from throwing to resolving, so
the timings are not equivalent work and are not evidence of a speedup. The
`:first` empty-prefix case still throws in both versions.

| Runtime | Entry | Input | Before ns | After ns |
| --- | --- | --- | ---: | ---: |
| .NET 10 | GTK | empty | 6725 ± 47 | 6810 ± 61 |
| .NET 10 | shared | empty | 1920 ± 17 | 1947 ± 27 |
| .NET 10 | GTK | namespace | 6661 ± 51 | 1545 ± 50 |
| .NET 10 | shared | namespace | 1958 ± 43 | 23.94 ± 0.37 |
| .NET 11 | GTK | empty | 6268 ± 142 | 6111 ± 129 |
| .NET 11 | shared | empty | 1729 ± 32 | 1720 ± 10 |
| .NET 11 | GTK | namespace | 6061 ± 52 | 1311 ± 10 |
| .NET 11 | shared | namespace | 1710 ± 21 | 23.45 ± 0.33 |

The empty-prefix intervals overlap on both runtimes and both entry points, so
those comparisons are inconclusive. The before snapshot was measured before
the correction and both versions were rerun after separate profiles. Raw
results are in `C:/Temp/rpf-namespace-bdn-final-{before,after}-net{10,11}.0-20261209`.

Separate 12-second .NET 11 EventPipe GcVerbose traces and dotTrace Sampling
snapshots are under `C:/Temp/rpf-namespace-traces-20261209`. In the before
shared namespace trace, allocation ticks attributed approximately 130 MB of
sampled `ArgumentException` and 359 MB of sampled exception-dispatch `SByte[]`
to `FolderDialogPlaces.ResolveRelativeLiteralPlace`. The after shared trace
did not sample an RPF allocation; this is not proof of zero allocations.
GTK's after trace sampled probe, queue ticket, delegate and list allocations,
including setup within the measured operation. Sampled byte totals reflect
different operation counts and do not establish per-operation allocation.
The installed dotTrace CLI cannot inspect the captured snapshots' self and
inclusive times, so no CPU bottleneck or performance sign-off is claimed.

The remaining longer invalid-prefix behavior, host-dependent drive exceptions,
Unix namespace implementation and native macOS and Windows Shell display
verification remain open.
