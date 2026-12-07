# Cleanup preview benchmark

This BenchmarkDotNet workload starts the real cleanup executable against an isolated Git repository with 128 or 2,048 generated files. Each measured operation includes the child process, Git checks, traversal and output capture. Set `RPF_CLEANUP_BENCH_DLL` to the Release build to measure, then run this project for `net10.0` or `net11.0`. BenchmarkDotNet 0.15.8 requires `--inProcess` for the .NET 11 host; the cleanup executable itself remains a separate process. Fixture repositories are created under the system temporary directory and are not deleted by the benchmark.

On Windows 11 x64 on 7 December 2026, SDK 11.0.100, the original and changed cleaners were measured with the default BenchmarkDotNet job, workstation GC and profilers off. Values are mean milliseconds per preview with 99.9% error bounds:

| Runtime | Files | Original | Changed |
| --- | ---: | ---: | ---: |
| .NET 10.0.15 | 128 | 211.6 ± 4.16 | 214.0 ± 4.08 |
| .NET 10.0.15 | 2,048 | 558.1 ± 11.13 | 543.8 ± 10.65 |
| .NET 11.0.0 | 128 | 210.1 ± 4.31 | 212.3 ± 4.40 |
| .NET 11.0.0 | 2,048 | 554.0 ± 9.78 | 534.2 ± 10.23 |

All paired intervals overlap; these results are inconclusive about a performance difference. The cleaner sources came from HEAD and the staged index; both builds used the checkout's local build targets, which contained unrelated uncommitted changes. The original .NET 11 binary was built with analyzers disabled solely because its existing `Process.ExitCode` analyzer errors prevented a baseline build. The changed binary built with analyzers enabled. The measured trees are smaller and faster than the 61,028-candidate checkout, so they do not measure the periodic five-second reports or establish large-tree performance.

Separate EventPipe sampled-thread-time and `GcVerbose` traces ran each cleaner on the same 10,240-file fixture. The allocation traces had 182 samples and no reported lost events in each run; sampled weights were 19.53 MB original and 19.60 MB changed on .NET 10, and 19.60 MB for each on .NET 11. These are statistical weights for the whole cleaner process, including startup, and exclude the separate Git processes. Strings attributed to `EnsureOrdinaryPath` dominated sampled RPF allocations: approximately 7.66 MB and 7.88 MB on .NET 10, and 7.56 MB and 7.45 MB on .NET 11. These existing path-validation allocations were not changed. The new progress text can allocate strings; its size and rate were not resolved by these short traces, and the messages are retained to expose progress on slow scans.

On .NET 11, sampled-thread-time self/inclusive proportions for `EnsureOrdinaryPath` were 7.49%/8.87% original and 7.31%/9.18% changed. Waits dominated the samples, so these are not isolated CPU times. The results do not establish zero allocations or performance on Fedora, network filesystems or the full repository.
