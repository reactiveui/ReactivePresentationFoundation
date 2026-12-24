# DataGrid row automation children

The workload attaches a grid to a StackPanel, loads the Aero2 theme, fixes a
500 by 250 viewport and enables column virtualization. It checks that setup
created cell peers. Each operation resets the item peer's children cache and
calls its public GetChildren entry point. Cases contain 2, 18 and 100 columns.
The operation is not inlined so allocation stacks can separate it from setup.

Run Release on net10.0 and net11.0 with BenchmarkDotNet in-process mode:

```powershell
dotnet run -c Release -f net11.0 -- --filter '*RowChildren*' --inProcess --warmupCount 6 --iterationCount 15
```

The --trace mode performs setup followed by one million 18-column operations.
Collect separate EventPipe sampled-thread and GcVerbose traces, then perform the
timed comparisons with collection stopped. Do not use MemoryDiagnoser as an
allocation audit.

Verification on 23 December 2026 used BenchmarkDotNet 0.15.8 on Windows 11 x64 (10.0.26300.9974), Intel Core Ultra 9 185H, .NET 10.0.15 and .NET 11.0.0,
workstation GC and the same harness and dependencies for both variants. The
baseline PresentationFramework.dll came from the preceding output164 build;
its two peer sources differ only by this batch. The changed assembly came from
this checkout. Raw traces, BDN results and logs remain outside the repository in
%TEMP%/rpf-grid-private-implementation. Hostless preflight, cached-operation and
intermediate generator-traversal results are rejected as final evidence.

The final profiler-free comparison used six warmups and fifteen iterations per
case, with three matching cases in every invocation. Mean and 99.9% confidence
half-width are nanoseconds:

| Runtime | Columns | Baseline | Changed |
|---|---:|---:|---:|
| net10.0 | 2 | 62.98 +/- 13.85 | 550.6 +/- 108.28 |
| net10.0 | 18 | 447.47 +/- 79.13 | 878.8 +/- 151.02 |
| net10.0 | 100 | 2030.22 +/- 250.22 | 884.5 +/- 96.61 |
| net11.0 | 2 | 57.00 +/- 8.892 | 421.5 +/- 92.40 |
| net11.0 | 18 | 364.52 +/- 58.037 | 704.3 +/- 68.55 |
| net11.0 | 100 | 1844.99 +/- 278.561 | 723.7 +/- 36.03 |

Intervals do not overlap. Correct uncached enumeration costs more for two and
eighteen columns, because it resolves the wrapper and enumerates realized cells
with header/details peers. At one hundred columns it is faster because it reads
only realized panel children. The old operation returned every column and omitted
ancillary peers, so these numbers compare different output behavior at the same
public entry point. Cached GetChildren calls are outside this workload.

Separate EventPipe SampleProfiler and GcVerbose captures ran one million
18-column operations. Filtering stacks to the non-inlined operation excludes
setup and harness allocations. Sampled allocation totals were 239,945,512 bytes
before and 112,022,464 after on .NET 10, and 239,945,464 before and 112,022,464
after on .NET 11. Baseline stacks sampled peer arrays, List<AutomationPeer> and
DataGridColumn enumerators. Changed stacks sampled only peer arrays and lists,
all attributable to DataGridRowAutomationPeer.GetChildrenCore constructing its
public child list. Approximate changed samples were 80 MB of arrays and 32 MB
of lists, or about 112 sampled bytes per operation. These are sampled estimates,
not exact per-type accounting or proof of zero allocation.

Pre-sizing by the realized panel count removed geometric list growth. Scanning
all presenter items was also measured and replaced by realized panel traversal;
the generator traversal remains the fallback for a custom presenter. Reusing the
previous result across an invalidation would mutate a list previously handed to
callers; constructing the refreshed list and its backing array remains necessary
for this API's current child-list ownership. No binding/event-wiring allocation
was sampled in the measured operation. Setup and retained heap were not audited.

Operation inclusive/self CPU samples were 241/6 before and 531/17 after on .NET
10, and 173/8 before and 427/9 after on .NET 11. The changed row child method
accounted for 436/15 and 378/6 inclusive/self samples respectively; its callees
account for most samples. These sampling counts include trace overhead and must
not be treated as elapsed timings. The timed comparison above ran with tracing
off. Raw final artifacts use the verified- prefix; failed panel-prefix launches
are excluded because their copied dependency closure was incomplete.

## Item-container property search follow-up

The FirstCell workload calls FindItemByProperty with property ID zero. The
MissingCellName workload scans 2, 18 and 100 columns for an absent name. The
--trace-first mode repeats its operation 50 million times; --trace-search repeats one million times
at 18 columns; legacy --trace still repeats children one million times.

A same-session Release comparison on Windows 11 x64, Intel Core Ultra 9 185H,
workstation GC, .NET 10.0.15 and 11.0.0 compared bb8bee8b against the property
search candidate. The same benchmark sources were copied into the baseline
checkout; production assemblies were built independently. BDN 0.15.8 used six
warmups and fifteen iterations with in-process emit, without a profiler.
Values below are mean +/- BDN error in nanoseconds:

| Runtime | Columns | Baseline FirstCell | Changed FirstCell |
| --- | ---: | ---: | ---: |
| net10.0 | 2 | 12.23 +/- 2.055 | 11.254 +/- 1.2252 |
| net10.0 | 18 | 14.20 +/- 2.478 | 11.388 +/- 0.9731 |
| net10.0 | 100 | 11.67 +/- 2.790 | 8.303 +/- 0.7286 |
| net11.0 | 2 | 11.39 +/- 1.704 | 9.397 +/- 1.9406 |
| net11.0 | 18 | 13.90 +/- 0.882 | 7.678 +/- 1.3979 |
| net11.0 | 100 | 10.66 +/- 1.604 | 7.972 +/- 0.7808 |

Overlapping error ranges are inconclusive. Concurrent host activity and visible
iteration variability limit every comparison, including nonoverlapping values;
no speedup is claimed. Baseline property searches throw before scanning, so
MissingCellName has no equivalent baseline successful operation. Raw BDN output
and separate EventPipe traces are in the external scratch directory
%TEMP%/rpf-grid-private-implementation/find-*; these are distinct from the earlier
children measurements above.

Separate EventPipe dotnet-sampled-thread-time profiles attributed the following
samples to DataGridItemAutomationPeer during FirstCell (inclusive/self): net10
baseline 479/382 of 1681 process samples, changed 546/451 of 1427; net11 baseline
393/322 of 1103, changed 359/328 of 1028. At the nominal 100 Hz these correspond
to sampled inclusive/self thread time of 4790/3820, 5460/4510, 3930/3220 and
3590/3280 ms respectively. They are sampled attribution, not timed operation
latencies or proof of a CPU bottleneck. GcVerbose captures for all four variants
contained no allocation samples with a row-peer frame. Setup/harness allocations
were outside that call chain. This does not prove zero allocations. The net11
captures overlapped an unrelated property-search profile and are unsuitable for
performance comparisons; timing above had collection disabled.

For one million 18-column absent-name scans, the changed GcVerbose captures
sampled 1,648,272,904 bytes of System.String and 1,384,520 bytes of System.Int32
on net10, and 1,648,691,136 / 428,872 bytes respectively on net11. These are sampled
attributions, approximately 1648 string bytes per scan, rather than exact object
counts. Representative stacks place both types in
DataGridCellItemAutomationPeer.GetNameCore -> AutomationPeer.GetName ->
DataGridItemAutomationPeer.TryReadSearchProperty -> FindItemByProperty ->
MissingCellName. Strings arise in DefaultInterpolatedStringHandler.ToStringAndClear;
integers in AppendFormatted. This is operation work, not setup. These allocations
remain a performance limitation of the existing fallback name implementation.
Caching the name was considered and rejected here because Item.ToString can
change without notification and Column.DisplayIndex changes on reorder; stale
names would break search correctness. Bypassing GetName was rejected because it
would skip realized-peer/attached-name behavior. No alternative implementation
was benchmarked and no allocation reduction is claimed. The integer samples are
not established as steady-state or unavoidable; formatting remains follow-up work.
The CPU sampler attributed inclusive/self row-peer samples of 3172/505 out of
3817 on net10 and 2718/430 out of 3246 on net11 (nominal sampled thread times
31720/5050 and 27180/4300 ms). No CPU bottleneck conclusion follows from these
profiles alone. The initial 50-million-scan collection was interrupted to bound
collection time; evidence above uses only completed one-million-scan captures.

## Disconnected item-container root check (24 December 2026)

The existing FirstCell workload calls the real public
IItemContainerProvider.FindItemByProperty(null, 0, null) entry point after creating
and realizing a grid under a StackPanel. It measures a disconnected tree, with
2, 18 and 100 columns. The baseline could return a provider for this tree; the
candidate checks root connectivity and returns null. This comparison measures
the cost of the corrected behavior, not equivalent successful searches.

The same-session Windows 11 x64 comparison used Intel Core Ultra 9 185H,
BenchmarkDotNet 0.15.8, concurrent workstation GC, Release net10.0 (.NET 10.0.15)
and net11.0 (.NET 11.0.0), in-process emit, six warmups and fifteen iterations.
Production work stays inside the measured entry point. Both builds passed with
zero warnings and errors. Complete baseline dependency closures were copied
before production edits; candidate closures were copied after the final build.
Each invocation executed all three matching cases. No profiler ran during timing.
Means and 99.9% confidence half-widths are nanoseconds:

| Runtime | Columns | Baseline | Candidate |
| --- | ---: | ---: | ---: |
| net10.0 | 2 | 10.86 +/- 0.430 | 27.88 +/- 1.270 |
| net10.0 | 18 | 11.05 +/- 0.919 | 29.07 +/- 2.245 |
| net10.0 | 100 | 11.55 +/- 0.102 | 28.69 +/- 2.438 |
| net11.0 | 2 | 6.977 +/- 0.1850 | 35.12 +/- 1.357 |
| net11.0 | 18 | 6.727 +/- 0.0662 | 32.50 +/- 3.137 |
| net11.0 | 100 | 7.830 +/- 0.0646 | 30.26 +/- 3.601 |

The candidate adds connectivity/owning-window checks and is slower in this
measurement; intervals do not overlap. BDN reported bimodal distributions in
baseline cases. Other repository builds occurred during candidate timing, so
these results cannot isolate the entire difference to the code change. No
optimization win is claimed. Connected canonical-row search and first-time
snapshot/root activation were not measured by this workload; these figures must
not be generalized to them. Linux and macOS performance were not measured.

Separate EventPipe sampled-thread-time and GcVerbose captures each ran fifty
million 18-column FirstCell calls per variant and runtime. Raw traces, complete
BDN reports, copied binaries, build logs and TraceEvent summaries are outside the
repository under %TEMP%/rpf-grid210. CPU captures had 911 baseline/579 candidate
process samples on net10 and 794/1758 on net11. Only 1/1 and 0/2 respectively
contained a DataGridItemAutomationPeer frame (inclusive); none had that frame as
the sampled leaf (self). At nominal 100 Hz those inclusive/self counts represent
10/0 versus 10/0 ms and 0/0 versus 20/0 ms of sampled thread attribution. Inlining
and short operations prevent useful bottleneck attribution; these are not timing
measurements.

All four GcVerbose captures had no sampled allocation stack containing a
DataGridItemAutomationPeer frame. Setup/harness allocations were excluded by that
frame filter, but absent frames and inlining limit attribution. This is not proof
of zero allocations, nor an exact per-operation allocation measurement. No new
allocated type or binding/event-wiring allocation can be attributed from these
captures; retained heap and first-time activation allocation were not audited.
The raw traces remain available for further attribution if those areas change.
