# Package page read failure evidence

The pinned Microsoft.WindowsDesktop.App 11.0.0 oracle, with roll-forward disabled, propagates NullReferenceException when a registered package returns a readable fixed-page stream whose Read method dereferences an absent value. The same fixture returned null on RPF before the change and propagates the exception after removing the package validating-loader guard. This evidence concerns package XML reading. It does not establish HTTPS, WinINet, urlmon, zone behavior or other loader errors.

Windows x64 Release net11.0 passed 27/27 tests without skips in the real Presentation test project. This includes both package source suites and FixedSourceReadFailureTests. The scratch shared oracle passed two cases on WPF 11 and changed RPF. It failed the package-read case on unchanged RPF. The native oracle used an STA executor. RPF uses its ordinary portable executor. No analyzer suppressions were added. The expanded selection passed 434/434 on Windows and Fedora. The PR matrix covers macOS.

## Timing

BenchmarkDotNet 0.15.8, Windows x64, Release, in-process toolchain, three warmups and twelve measured iterations. PageSourceReadFailureBenchmarks invokes the real PageContent.GetPageRoot entry point with one or sixteen failed reads. Package creation and registration occur in setup. Baseline references unchanged main at 36cfe573, changed references the document worktree with the validating-loader guard removed. Profilers were off during timing.

| Runtime | Reads | Baseline mean ± error, microseconds | Changed mean ± error, microseconds |
|---|---:|---:|---:|
| net10.0 | 1 | 99.32 ± 40.09 | 99.67 ± 43.37 |
| net10.0 | 16 | 2944.40 ± 1173.58 | 3482.50 ± 1723.50 |
| net11.0 | 1 | 102.3 ± 39.76 | 101.7 ± 41.34 |
| net11.0 | 16 | 3206.0 ± 1498.38 | 3056.8 ± 1254.88 |

Every comparison overlaps and is inconclusive. The machine also compiled other repository work during portions of the run. Iteration times varied substantially. These results support no speedup, regression, or allocation-free claim. Initial scratch harness builds failed because generated sources from another variant were included and because an obsolete command-line option was used. The completed runs used explicit source items and valid BenchmarkDotNet options.

## Allocation and CPU profiles

Separate net10.0 EventPipe runs collected the sample profiler and GcVerbose for 20,000 single-read operations, with no benchmark timing active. TraceEvent inspected stacks containing PageContent.GetPageRoot, excluding unrelated harness allocations. Baseline captured 1041 CPU samples, 658 inclusive at this entry point and zero self. Changed captured 1156, 866 inclusive and zero self. These are sampled stack counts, and establish no particular internal CPU bottleneck.

Allocation samples attributed 384,835,512 bytes to baseline entry-point stacks and 497,564,744 bytes to changed entry-point stacks. These sampled totals differ and cannot establish an exact per-call allocation regression. Dominant sampled baseline/changed types were Char[] (128,264,064/166,464,056 bytes), String (88,968,344/102,100,496), Byte[] (62,832,552/81,473,736), Uri (15,982,888/22,515,456), and ContentType (14,495,104/19,199,600). XmlTextReaderImpl, URI state, dictionaries and XML namespace storage also appear. Their call chain runs through PageContent.GetPageRoot, package fixed-payload materialization and XML reading. This exceptional parsing path allocates XML readers, buffers and exception state. Removing those types was outside the behavior correction and no allocation improvement is claimed.

Raw traces, reader tools, timing exports and logs remain outside the repository under the task scratch directories rpf-doc246-perf and rpf-document-oracle246 in the Windows temporary directory.

Timing and traces precede the final removal of the unused private LoadOptions wrapper. The final package-source test run verifies that cleanup. No performance claim is made for the private signature cleanup.

The permanent benchmark calls GetPageRoot directly and counts exceptions originating in the fixture stream’s Read method. The test verifies the exact exception type. Both Release targets compiled without diagnostics. The scratch timings exclude the permanent filter’s method lookup.
