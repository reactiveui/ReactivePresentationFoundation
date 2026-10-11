# Relative custom-place classification

This working-tree experiment compares the existing uncommitted resolver with a
span-based classifier. The baseline source is preserved at
`C:/Temp/rpf-folder-places-pre-scanner-1208.cs`. The benchmark uses the real
`FolderDialogPlaces.ResolveCancellable` entry point with prepared inputs, a
cached Desktop callback and a deterministic filesystem callback. It does not
measure native GTK or Cocoa dialogs or filesystem traversal.

The baseline SHA256 is `AB39DC8C8DFCA057002ED09D048670595DFB33F249AE5583C4494FB34F568949`;
the measured candidate SHA256 is `635B78E1AAB8FD569A868856A16B9092219CE8C4DB70A17843EB4A361C073A84`.
The final baseline build supplied the saved file through the validation-only
`RPFFolderPlacesSource` property; the candidate used the working source.

A later path-joining candidate has SHA256
`180F4602E6B9B345FADF845414468E0792AF37B0277AE6EF9BF2EADDF8F9872D`.
For the measured deep and trailing examples, a warmed thread-local check on
Windows reported 88 and 56 bytes per operation on both runtimes, respectively;
the preceding scanner version reported 88 and 104 bytes. On Fedora with
Windows-built binaries, the later candidate reported 80 and 48 bytes, versus
160 and 144 bytes previously. The remaining strings hold the resolved output;
the committed pass-through baseline did not construct that path. These counters
are regression checks alongside the separate allocation samples, not a proof
about other paths or all allocations. The exact final candidate and committed baseline are measured below.

On Windows, the pre-change BenchmarkDotNet baseline used Release, five warmups
and fifteen iterations. Values are mean ± half the 99.9% confidence interval;
net10 uses the standard toolchain, while net11 uses the in-process toolchain.
The Windows host was an Intel Core Ultra 9 185H with workstation GC and
runtimes 10.0.15 and 11.0.0.
Comparisons must use the same runtime and toolchain.

| Input | net10 | net11 |
| --- | ---: | ---: |
| `parent\..\leaf` | 117.60 ± 3.676 ns | 88.07 ± 2.151 ns |
| `parent\child` | 84.95 ± 1.793 ns | 82.77 ± 1.609 ns |
| `parent\child\` | 77.19 ± 1.172 ns | 78.88 ± 2.526 ns |
| `parent\child\grandchild\leaf` | 111.47 ± 2.919 ns | 128.63 ± 11.299 ns |

Separate GcVerbose captures sampled `System.String` and `System.String[]`
allocations at the two nested classifiers' `Split` calls and at the trailing
classifier. The samples identify allocation sites; their weighted byte totals
are not exact per-operation allocations. Sampling dotTrace snapshots were also
captured separately. Raw results, traces and allocation analysis are under
`C:/Temp/rpf-nested-baseline-net10`, `C:/Temp/rpf-nested-baseline-net11` and
`C:/Temp/rpf-nested-traces-1208`.

After the separate captures, both variants were rebuilt and timed again with
profiling off. These are mean ± half the 99.9% confidence interval in ns:

| Input | net10 baseline | net10 candidate | net11 baseline | net11 candidate |
| --- | ---: | ---: | ---: | ---: |
| `parent\..\leaf` | 122.01 ± 3.664 | 31.20 ± 3.316 | 100.81 ± 1.227 | 31.91 ± 0.668 |
| `parent\child` | 115.12 ± 2.884 | 45.59 ± 5.396 | 92.38 ± 2.308 | 44.78 ± 0.622 |
| `parent\child\` | 92.67 ± 1.423 | 52.90 ± 1.124 | 83.41 ± 0.961 | 51.17 ± 0.433 |
| `parent\child\grandchild\leaf` | 132.49 ± 1.403 | 53.96 ± 3.026 | 124.09 ± 1.547 | 57.24 ± 0.333 |

The intervals do not overlap for these isolated managed workloads. This does
not measure full chooser latency. After the change, the sampled allocation
reports no longer show `Split` allocations at the nested classifiers or the
trailing classifier. Output construction still samples strings from path
combination and replacement. These are sampled sites, not exact bytes per
operation or evidence of zero allocations. Separate EventPipe thread-stack
samples were inspected: in the net10 nested baseline, `String.SplitInternal`
accounted for 0.16% inclusive and 0.13% exclusive samples; it was absent from
the candidate's top 30. These reports were dominated by a GC polling thread
(97.61% baseline, 97.84% candidate), so those percentages are not reliable
CPU-time attribution. The dotTrace snapshots have not been inspected in a viewer;
scheduler-aware CPU self/inclusive attribution remains unverified.
The first net11 candidate snapshot attempt produced no snapshot; a retry
succeeded. The comparison and raw analysis are in the scratch directories
named above and `C:/Temp/rpf-nested-repeat-*`. A profiler-off scanner-only
comparison after the thread-stack captures also showed non-overlapping intervals:

| Input | net10 baseline | net10 candidate | net11 baseline | net11 candidate |
| --- | ---: | ---: | ---: | ---: |
| `parent\..\leaf` | 120.02 ± 9.039 | 28.34 ± 5.331 | 102.33 ± 6.003 | 29.60 ± 1.108 |
| `parent\child` | 118.36 ± 1.218 | 43.73 ± 5.790 | 98.54 ± 5.720 | 47.16 ± 0.774 |
| `parent\child\` | 95.39 ± 4.880 | 49.03 ± 0.657 | 91.46 ± 3.360 | 59.69 ± 3.277 |
| `parent\child\grandchild\leaf` | 131.43 ± 2.020 | 50.69 ± 0.781 | 124.91 ± 2.650 | 59.18 ± 2.634 |

Results are under `C:/Temp/rpf-nested-final-*`. Linux and macOS performance
was not measured.

## Committed baseline and current candidate

The committed baseline at `2274f280a` passes these relative paths through. The
current candidate (SHA256 `2E7972AD0ABC9F6AAF50A2ABE7CCD085B77BF7F30882180E9FBFDBE89AF30942`)
classifies the paths and constructs Desktop-relative results or rejects a
parent form. The benchmark checks each version's expected output. Their
behavior differs; this comparison measures the cost of the added behavior.

After separate GcVerbose and dotTrace captures, profiler-off BenchmarkDotNet
runs on the Windows host described above used five warmups and 15 iterations.
The values below are mean ± half the 99.9% confidence interval, in nanoseconds.
The net10 baseline included multimodal distributions. Net11 uses the
in-process toolchain, so compare only within a runtime and toolchain.

| Input | net10 main | net10 candidate | net11 main | net11 candidate |
| --- | ---: | ---: | ---: | ---: |
| `parent\..\leaf` | 4.988 ± 0.9462 | 32.16 ± 1.322 | 5.774 ± 0.2342 | 25.29 ± 0.195 |
| `parent\child` | 5.113 ± 0.8893 | 45.98 ± 1.872 | 4.862 ± 0.1256 | 40.08 ± 0.221 |
| `parent\child\` | 4.775 ± 0.6638 | 41.32 ± 0.282 | 4.990 ± 0.1892 | 44.74 ± 0.334 |
| `parent\child\grandchild\leaf` | 4.624 ± 0.8220 | 49.94 ± 0.245 | 4.841 ± 0.0974 | 52.13 ± 0.524 |

The intervals do not overlap, but the baseline does less work and does not
produce the same results. The earlier `rpf-nested-approved-*` comparison used
a different candidate and overlapped another process; it is inconclusive for
this version.

GcVerbose samples for the current nested and trailing workloads on both
runtimes attribute `System.String` allocations to `ResolvePlace` and path
construction helpers. Baseline samples contain startup and tracing allocations
but no resolver allocation samples. These are sampled, weighted bytes, not
exact per-operation totals. In separate warmed thread-local checks over 100,000
operations, the baseline recorded 0 bytes for both inputs on Windows. The
candidate recorded 88 bytes per deep path and 56 per trailing path on Windows,
and 80 and 48 respectively on Fedora using Windows-built binaries, on each
runtime. These checks do not cover all allocations or inputs.

The traces, dotTrace snapshots, allocation analysis and raw timing reports are
under `C:/Temp/rpf-places-exact-baseline-1208`,
`C:/Temp/rpf-places-exact-candidate-1208` and `C:/Temp/rpf-places-exact-*-bdn*`.
The dotTrace snapshots have not been inspected in a viewer, so reliable CPU
self/inclusive attribution remains unverified. Full chooser latency, Linux
timings, native Cocoa and visual parity were not measured.