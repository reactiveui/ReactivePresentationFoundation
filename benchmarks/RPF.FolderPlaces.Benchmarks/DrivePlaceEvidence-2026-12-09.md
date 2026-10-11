# Drive-relative custom-place candidate: 9 December 2026

This is evidence for an uncommitted candidate, not a parity or performance claim.
The workload runs the production GTK worker and the shared resolver through
`SingleDotBenchmarkAdapter` with deterministic directory and known-folder
callbacks. It does not measure a native chooser or real filesystem latency.
Each input contains one place. The drive input is `C:first`; the controls are an
absolute colon-containing spelling, an ordinary name, and `rpf:folder`.
The unchanged baseline accepts the drive input; the candidate throws and catches
`ArgumentException`. Thus the drive results measure different behavior.

Windows x64, Release, BenchmarkDotNet in-process, five warmups and 15 measured
iterations, profiler off. Values are mean ± BenchmarkDotNet's 99.9% error in ns.
Both binaries used the same corrected benchmark assembly with separately built
baseline and candidate production resolver assemblies. An earlier run with an
incorrect Windows absolute control was discarded. Raw results are in
`C:/Temp/rpf-drive-bdn-corrected-{baseline,candidate}-net{10,11}.0-20261209`.

| Runtime | Entry | Input | Baseline ns | Candidate ns |
| --- | --- | --- | ---: | ---: |
| .NET 10 | GTK | absolute | 1449.32 ± 15.43 | 1542.68 ± 28.70 |
| .NET 10 | GTK | drive | 1525.42 ± 19.28 | 6916.97 ± 60.56 |
| .NET 10 | GTK | normal | 1626.37 ± 25.08 | 1513.82 ± 20.98 |
| .NET 10 | GTK | scheme | 1557.23 ± 51.14 | 1581.48 ± 65.79 |
| .NET 10 | shared | absolute | 9.04 ± 0.16 | 8.59 ± 0.09 |
| .NET 10 | shared | drive | 25.02 ± 0.46 | 2007.46 ± 18.64 |
| .NET 10 | shared | normal | 47.50 ± 1.57 | 39.13 ± 0.59 |
| .NET 10 | shared | scheme | 20.89 ± 0.23 | 21.64 ± 0.25 |
| .NET 11 | GTK | absolute | 1412.33 ± 15.00 | 1379.50 ± 7.15 |
| .NET 11 | GTK | drive | 1450.45 ± 37.68 | 6208.22 ± 115.24 |
| .NET 11 | GTK | normal | 1477.39 ± 13.90 | 1451.85 ± 18.86 |
| .NET 11 | GTK | scheme | 1369.13 ± 7.73 | 1415.71 ± 8.23 |
| .NET 11 | shared | absolute | 8.18 ± 0.30 | 7.90 ± 0.21 |
| .NET 11 | shared | drive | 25.33 ± 0.52 | 1776.14 ± 21.17 |
| .NET 11 | shared | normal | 45.09 ± 0.79 | 36.77 ± 0.59 |
| .NET 11 | shared | scheme | 19.36 ± 0.46 | 20.50 ± 0.45 |

Repeating the GTK absolute and scheme controls with the same settings gave
.NET 10 baseline/candidate absolute 1492 ± 34 / 1493 ± 20 ns and scheme
1522 ± 37 / 1537 ± 19 ns; .NET 11 absolute 1351 ± 15 / 1428 ± 27 ns and
scheme 1384 ± 35 / 1422 ± 12 ns. The repeated .NET 10 intervals overlap;
the .NET 11 absolute change reversed direction relative to the first comparison.
These controls are inconclusive across runs, and no cause has been established.
Raw repeats are under `C:/Temp/rpf-drive-bdn-controls-*`.

Separate 12-second .NET 11 EventPipe `gc-verbose` traces are under
`C:/Temp/rpf-drive-traces-20261209`. Their sampled allocation ticks attributed
approximately 133 MB of `ArgumentException` samples and 364 MB of `SByte[]`
exception-dispatch samples to `FolderDialogPlaces.ResolveRelativeLiteralPlace`
in the candidate shared-drive workload. GTK candidate samples attributed about
89 MB of `ArgumentException` and 90 MB of exception-dispatch `SByte[]` to
`GtkFolderCustomPlacesProbe.ResolveUsablePath`; other GTK probe, ticket, list,
delegate and worker allocations also occurred. These are sampled byte estimates
over different operation counts, not per-operation allocations. The baseline
shared trace did not sample an RPF allocation; that is not proof of zero
allocations. GTK setup and worker costs are included in its measured operation.
Throwing is required for the tested WPF error contract; avoiding the exception
would change that behavior. No rendering or frame workload was measured.

Separate dotTrace Sampling snapshots were captured for baseline and candidate
GTK and shared-drive workloads. The GTK candidate required safer sampling on
retry. The command-line collector did not expose readable self and inclusive
sample times, so no CPU bottleneck or keep-or-revert conclusion is claimed.
Native macOS and actual Windows Shell dialogs remain unverified.
