# Browser popup polling measurements

The optional `rpf_servo_engine_popup_pending` query avoids setting up a temporary child session when no popup is waiting. A controlled comparison on 14 October 2026 measures this change against the same current Rust adapter with only that query removed. Both use the same real Servo engine. Older engines continue through the existing adoption path.

## Local results

These are batch times, in microseconds. Errors are BenchmarkDotNet's half-widths of the 99.9% confidence intervals. A batch performs the stated number of empty polls and one owner-thread handoff; the zero-poll case measures that handoff's fixed cost.

| Runtime | Polls | Baseline, µs | Candidate, µs |
| --- | ---: | ---: | ---: |
| .NET 10.0.12 | 0 | 30.90 ± 2.010 | 30.39 ± 1.397 |
| .NET 10.0.12 | 4,096 | 811.36 ± 20.822 | 268.03 ± 10.013 |
| .NET 10.0.12 | 16,384 | 3,115.63 ± 104.696 | 955.81 ± 24.310 |
| .NET 11 RC 2 | 0 | 27.17 ± 0.361 | 29.49 ± 1.528 |
| .NET 11 RC 2 | 4,096 | 765.66 ± 2.391 | 270.17 ± 14.469 |
| .NET 11 RC 2 | 16,384 | 3,067.65 ± 137.560 | 1,050.87 ± 42.472 |

The non-empty batch intervals do not overlap. The earlier .NET 10 A/B/B/A sweep also resolves an improvement at both sizes, although its first baseline and the second candidate's larger batch show substantial timing drift. The later table uses the separate runs with resolved GC traces (`355`–`356`); the .NET 11 pair is `346`–`347`. Raw earlier results are retained, rather than discarded. The baseline's zero-poll distribution in `355` is bimodal, so no fixed-cost improvement is claimed.

This is a local improvement to empty popup polling, not an overall browser, rendering, application or Microsoft WPF performance comparison. No Windows, macOS, ARM, Raspberry Pi or mobile benchmark is established by this run.

## Method and attribution

BenchmarkDotNet 0.15.8 runs in process with five warmups and fifteen measured iterations, workstation GC, and a permanent owner thread. Each case opens a real 1 × 1 browser view, enables popups, validates every poll returns no child, then closes the view. Final native runtime retirement is verified. Setup is outside the measured batch; actual native polling remains inside it.

The host is Ubuntu 24.04.5 under WSL on an Intel Core i7-12650H. Processes are pinned to CPUs 0 and 2, one logical CPU from each selected physical core, with `DOTNET_PROCESSOR_COUNT=2`. Heavy work is serialized. Process priority and the physical host's frequency governor are not controlled; these measurements retain shared-machine limitations.

The engine is Servo revision `aac43a3f31a259f04a574f5ec4e959c943ad7cc7` with RPF's independently written extensions. Its SHA-256 is `CDDF6B3F95CCE1899F64647836B11A2B6E4E350769B05D852DA3117CB9CEF288`. The controlled baseline adapter is `4F1D6D73A7439AE9C5060E5EBF2EFDD27D1009F586191CE9AE00F18830CF6AC4`; the candidate is `391FB596AB5EB000024C91556436364AA24A60E75235C663D4497A3D97D8817F`. Both adapters are strict Release builds from the same dependency lock file. The source base is upstream `f56d8fd` plus the current uncommitted browser work.

Resolved `GcVerbose` traces contain 106/107 allocation ticks for the .NET 10 baseline/candidate and 107/107 for .NET 11. No sampled managed allocation is attributed to `PopupPollWorker.PollCore`. One .NET 10 candidate tick lacks a stack. Across the entire process, including setup, harness and background activity, inclusive polling samples account for 8.73%/6.62% on .NET 10 and 5.43%/4.35% on .NET 11. These shares are not fractions of UI frame time. Sampling cannot establish that a path allocates exactly zero bytes, and the small MemoryDiagnoser byte totals are not attributed native allocations.

Native allocation totals remain unverified. Heaptrack's launcher captures (`348`–`350`) did not track the subject; direct capture `351` crashed during initialization, and software-rendering capture `352` stalled and was stopped after verifying its owned process identity. Neither supplies allocation or leak evidence. The early .NET 10 GC traces (`341`–`342`) also lacked resolved stacks and are superseded for attribution by `355`–`357`.

The local full JSON/CSV/Markdown reports and traces are under `artifacts/local-linux/workspace/artifacts/browser-popup-*`. Console logs and trace summaries are under `artifacts/browser-popup-*.log`. The controlled baseline's source manifest is `artifacts/browser-popup-benchmark/controlled-baseline-338/source-sha256.txt`. Measurement source snapshots are kept in [the validation record](validation/browser-popup-performance/README.md).

See [BenchmarkDotNet's EventPipe documentation](https://benchmarkdotnet.org/articles/configs/diagnosers.html) for profiler configuration and [heaptrack's documentation](https://github.com/KDE/heaptrack) for native allocation profiling. The retained results concern correctness and regression measurement of this specific path; complete WebBrowser compatibility remains a separate verification effort.
