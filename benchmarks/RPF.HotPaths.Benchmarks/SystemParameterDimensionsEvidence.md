# System parameter dimensions evidence (2026-12-23)

The workload reads six public caption, frame, border and scrollbar getters per operation. Production code remains inside the measurement. The change replaces constant portable defaults with the existing platform cache on Windows. Other platforms retain their defaults.

Windows 11 build 26300.9974, Core Ultra 9 185H, Concurrent Workstation GC, Release BenchmarkDotNet 0.15.8 in-process, six warmups and eighteen 300ms iterations:

| Runtime | Baseline mean ±99.9% error | Changed mean ±99.9% error |
| --- | --- | --- |
| net10.0 | 0.1458 ±0.1506 ns | 130.3 ±14.75 ns |
| net11.0 | 0.1533 ±0.1096 ns | 160.8 ±14.16 ns |

The baseline constant getters fold into a constant result: BenchmarkDotNet reports ZeroMeasurement. No ratio is meaningful. The changed cost buys native platform values and notification/cache behavior. Concurrent compilation and severe memory pressure produced noisy/multimodal measurements; these measurements do not establish a stable performance regression size or an optimization win.

EventPipe GcVerbose baseline and changed net10.0 traces, and baseline and changed net11.0 traces, contain no allocation samples attributed to System.Windows call sites. This is insufficient to prove zero allocations. Setup and BenchmarkDotNet harness allocation must not be attributed to the getters. No retained-heap conclusion was attempted.

The baseline CPU capture recorded 35,597 samples and no System.Windows inclusive or self samples because the constants inline. Separate changed net11.0 EventPipe sampled-thread-time capture recorded 84,835 stack samples; the broad System.Windows filter found 5,221 inclusive and 5,142 self samples (approximately 52.21s/51.42s sampled thread time at 100Hz). These include framework/harness initialization and do not isolate a getter bottleneck. Profilers were disabled for timed runs.

Raw BDN results and .nettrace files are outside the repository under the user's temporary directory, prefixed metrics165-. Focused TUnit coverage and native WPF comparison captures are in ignored artifacts/metrics165. All 19 changed dimensions matched genuine WPF 11.0.0 values on this Windows host; this does not establish parity for every DPI or setting.
