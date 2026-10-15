# Popup polling measurement record

See [the results and limits](../../browser-benchmarks.md). The independently written C# sources here are exact measurement snapshots stored as text. They are not part of the runtime or SDK packages. The RPF MIT license applies.

| Snapshot | Used by |
| --- | --- |
| `RpfPopupPollBenchmark.cs.txt` | Original .NET 10 A/B/B/A timing runs `341`–`344` and fixed allocation preflight |
| `RpfPopupPollBenchmarkProfile.cs.txt` | .NET 10 timing and resolved GC traces `355`–`356` |
| `RpfPopupPollBenchmark11.cs.txt` | .NET 11 timing and resolved GC traces `346`–`347` |
| `RpfPopupPollWorker.cs.txt` | Identical owner-thread/native polling workload in every run |
| `RpfAnalysePopupTrace.cs.txt` | Trace summaries `353` and `357` |
| `RpfPreparePopupBenchmark.cs.txt` | Controlled baseline source creation `338` |

For a reproduction, copy the desired driver and `RpfPopupPollWorker.cs.txt` into a temporary directory, removing only the `.txt` suffix. Use the pinned .NET SDK and actual ABI-compatible Linux engine described in the results. Set absolute `RPF_POPUP_BENCHMARK_ADAPTER`, `RPF_SERVO_ENGINE_PATH` and `RPF_POPUP_BENCHMARK_TRACE` paths before starting. Build each driver in Release before measurement, then run the compiled driver with `--filter "*EmptyPopupPollBenchmark*" --artifacts <fresh-directory> --gc-profile`. Pin the process with `taskset -c 0,2` only after checking the machine's CPU topology. Change the CPU choice for another host.

The baseline-preparation snapshot expects the exact source markers present in this record's revision and refuses an existing output directory. Later source changes may require a new controlled baseline and fresh measurements. Build both Rust variants with the same toolchain, dependency lock file and Release options. Re-run the baseline in the same session and retain all BenchmarkDotNet reports, including noisy results. The driver prints adapter/engine SHA-256 identities and fails if a benchmark report is missing or invalid. It also validates every empty poll and final native shutdown.

`managed-net10.jsonl` and `managed-net11.jsonl` retain the completed trace-analysis output, including sample counts and unresolved-stack counts. Their absolute paths identify the original local artifacts; the trace binaries and external engine remain ignored local inputs. A no-sampled-allocation result does not establish exact zero allocation, and these GC summaries do not measure native allocations. Failed heaptrack captures provide no allocation or leak totals.

For the 15 October point increment, the exact staged Rust crate is exported independently of the unfinished dialog changes. Windows strict Release builds pass in `423`/`427`; Linux formatting, strict Release and all-target Clippy pass in `424`. The real-engine handle regression passes against that staged Linux adapter in `425`, with one test and no skips. It performs 4,096 empty polls and checks that the next native handle immediately follows its parent. The test restores the complete development adapter byte-exact after the isolated run; MTP inspects its fresh coverage report. This verifies the published increment's native path and does not expand the benchmark's platform or performance claims.
