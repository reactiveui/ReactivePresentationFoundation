# Longer colon-prefix candidate: 9 December 2026

This records an uncommitted candidate. The baseline accepts several invalid
prefixes; the candidate rejects them before later places. Both versions use
the production GTK probe worker and shared resolver with deterministic callbacks
and one place. The benchmark excludes real filesystem and native chooser
latency. The 128-character cases use a string of 128 `a` characters followed
by `_:first` (long-invalid), `:first` (long-valid), or no suffix (long-normal).
The short cases use `a_:first`, `éé:first`, `11:first` (multi), and `folder`
(normal). Rejected-input timing compares different behavior and is not a
speedup or regression measurement.

Windows x64, Release .NET 10.0.15 and .NET 11.0.0, BenchmarkDotNet in-process,
five warmups and 15 measured iterations, profiler off. Values are mean ±
BenchmarkDotNet's 99.9% error in ns. The original and current production
assemblies were measured with the same benchmark fixture. The raw rejected
input runs are under `C:/Temp/rpf-long-prefix-final-invalid-*`; the 128-character
runs are under `C:/Temp/rpf-long-prefix-original128-bdn-*`.

| Runtime | Entry | Input | Original ns | Candidate ns |
| --- | --- | --- | ---: | ---: |
| .NET 10 | GTK | invalid | 1524 ± 32 | 6995 ± 169 |
| .NET 10 | shared | invalid | 19.62 ± 0.25 | 2049 ± 52 |
| .NET 10 | GTK | unicode | 1549 ± 30 | 6669 ± 42 |
| .NET 10 | shared | unicode | 20.17 ± 0.39 | 1939 ± 22 |
| .NET 10 | GTK | long-invalid | 1581 ± 36 | 6780 ± 41 |
| .NET 10 | shared | long-invalid | 35.81 ± 1.67 | 2042 ± 26 |
| .NET 10 | GTK | long-normal | 1564.77 ± 17.95 | 1592.31 ± 21.02 |
| .NET 10 | shared | long-normal | 66.18 ± 1.52 | 63.75 ± 0.60 |
| .NET 10 | GTK | long-valid | 1490.12 ± 14.68 | 1534.75 ± 16.17 |
| .NET 10 | shared | long-valid | 35.33 ± 0.37 | 79.52 ± 0.69 |
| .NET 11 | GTK | invalid | 1353 ± 43 | 6397 ± 58 |
| .NET 11 | shared | invalid | 19.02 ± 0.35 | 1886 ± 19 |
| .NET 11 | GTK | unicode | 1426 ± 12 | 6574 ± 112 |
| .NET 11 | shared | unicode | 19.19 ± 0.30 | 1905 ± 19 |
| .NET 11 | GTK | long-invalid | 1449 ± 19 | 6488 ± 52 |
| .NET 11 | shared | long-invalid | 33.36 ± 1.07 | 1995 ± 17 |
| .NET 11 | GTK | long-normal | 1529.39 ± 50.48 | 1407.91 ± 18.35 |
| .NET 11 | shared | long-normal | 63.64 ± 0.78 | 58.11 ± 0.54 |
| .NET 11 | GTK | long-valid | 1394.59 ± 11.92 | 1389.83 ± 22.30 |
| .NET 11 | shared | long-valid | 32.58 ± 0.24 | 75.56 ± 0.71 |

The .NET 10 long-normal intervals overlap; the .NET 11 GTK long-valid
intervals overlap. These comparisons are inconclusive. Repeating the shared
long-valid case gave .NET 10 original/candidate 34.55 ± 1.45 / 74.25 ± 0.31 ns
and .NET 11 30.09 ± 1.12 / 69.97 ± 0.31 ns. The candidate checks every
character of a valid prefix, while the original did not validate it. A cached
`SearchValues<char>` or vectorized scanner has not been evaluated; CPU profiles
have not been inspected, so no bottleneck or final performance sign-off is
claimed. Repeat results are under `C:/Temp/rpf-long-prefix-original128-repeat-*`.

The first implementation scanned before shared resolver classification. A
later placement moved the check into the existing unobserved-path branch; its
repeat reduced ordinary-name cost but made accepted colon prefixes slower.
The current version handles colon paths once after explicit-relative validation
and retains the original GTK check. In a profiler-free comparison against the
intermediate placement, shared long-valid measured 93.85 ± 1.07 / 81.81 ± 0.37 ns
on .NET 10 and 92.30 ± 0.44 / 75.01 ± 0.40 ns on .NET 11; short multi-prefix
measured 28.59 ± 0.88 / 25.19 ± 0.71 ns and 30.56 ± 0.50 / 21.81 ± 0.55 ns.
The .NET 10 ordinary-name intervals overlap. These compare two candidate
implementations, not the original unvalidated behavior. Raw comparisons and
the earlier targeted repeats are under `C:/Temp/rpf-long-prefix-single-bdn-*`
and `C:/Temp/rpf-long-prefix-opt-repeat-*`. The GTK long-invalid intervals
overlapped in the targeted repeats on both runtimes; other GTK results moved
between runs and are not attributed to a specific cause.

Separate 12-second .NET 11 EventPipe GcVerbose traces are under
`C:/Temp/rpf-long-prefix-original128-traces-20261209`. For the candidate's
128-character rejected input, allocation ticks attributed approximately 135 MB
of sampled `ArgumentException` and 370 MB of sampled exception-dispatch
`SByte[]` to `FolderDialogPlaces.ResolveRelativeLiteralPlace`; GTK attributed
about 92 MB of sampled `ArgumentException` and 87 MB of sampled dispatch
`SByte[]` to `GtkFolderCustomPlacesProbe.ResolveUsablePath`. These sampled
bytes cover different operation counts and are not per-operation allocations.
The exception is required for the tested WPF behavior. GTK probe, ticket,
delegate and list setup are included in its operation.

For the 128-character ordinary shared input, both traces sampled `System.String`
at the desktop-relative path construction. A separate warmed thread-local
counter measured 28,800,000 bytes over 100,000 operations for both original
and candidate: 288 bytes per operation in this fixture. The absolute result
string is needed for the resolver's desktop-anchored output; returning the
relative input would change that behavior. `Path.Join` or `string.Create`
would still require a result string and were not measured as alternatives.
The counter is a regression check, not a substitute for the traces. No render
or frame workload was measured.

Separate dotTrace Sampling snapshots were captured for original, intermediate
and current workloads, including long normal and invalid inputs. The installed
CLI cannot inspect their sampled self and inclusive times, so those details and
the keep-or-revert performance decision remain open. Raw traces and snapshots
remain outside the repository.
