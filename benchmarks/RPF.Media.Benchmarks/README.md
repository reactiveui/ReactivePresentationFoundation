# Media source admission

Windows x64 Release at eeae362f and the HTTP admission change. The actual Open entry point receives a valid UTF-8 packet and a nonexistent session handle. Files reach handle lookup in both builds. HTTPS changes from rejection to lookup. No connection or decoding is timed. The public player integration tests cover those steps.

BenchmarkDotNet ran in process without profilers for five warmups and twelve 250 ms iterations per case. Both builds used the same workload assembly, host and default GC. The length is the variable path segment. Results are means ± half the 99.9% confidence interval in ns.

| Runtime | Path | Length | Baseline | Change |
|---|---|---:|---:|---:|
| 10 | File | 12 | 59.67 ± 3.52 | 43.11 ± 2.52 |
| 10 | File | 180 | 78.39 ± 0.84 | 61.67 ± 2.15 |
| 10 | HTTPS | 12 | 43.56 ± 2.77 | 47.24 ± 2.89 |
| 10 | HTTPS | 180 | 67.40 ± 3.21 | 61.74 ± 1.98 |
| 11 | File | 12 | 56.17 ± 3.83 | 61.61 ± 13.35 |
| 11 | File | 180 | 77.94 ± 5.57 | 83.71 ± 13.96 |
| 11 | HTTPS | 12 | 42.60 ± 3.03 | 61.58 ± 16.68 |
| 11 | HTTPS | 180 | 70.00 ± 8.80 | 91.13 ± 26.36 |

The .NET 10 file results are lower. The short HTTPS intervals overlap and the longer HTTPS case measures different outcomes. A concurrent test run affected .NET 11 measurements. Treat that runtime as inconclusive. The behavior correction is the reason for the change.

## Independent profiles

The trace mode submits 500,000 long HTTPS packets. EventPipe sampled thread time counted 7 self and 41 inclusive samples at MediaEngine.Open on .NET 10 before the change and 1 and 59 after. On .NET 11 these counts were 9 and 23 before and 9 and 29 after. These brief stacks do not identify a reliable bottleneck.

Separate GC verbose traces attributed approximately 227 MB of strings, 24 MB of UTF8Encoding and 25 MB of encoder and decoder fallback samples to Open on each baseline. After sharing the strict encoding, only string samples (about 228 MB per runtime) remained at this site. The call chain is SourceBenchmarks.Admit → NativeMethods.Open → MediaEngine.Open → GetString. The managed session needs an owned string after the packet is unpinned. Retaining a pointer or a span would violate that lifetime. Allocation ticks are estimates, excluding samples without Open on the stack. Playback and event wiring are outside this workload.
