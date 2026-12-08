# Input-scope converter metadata

This comparison measures `TypeDescriptor.GetConverter` after
setup and `Attribute.GetCustomAttribute` for `InputScope` and `InputScopeName`.
Setup checks both the resolved converter type and the expected version string.
The baseline uses the declarations and API snapshots from main at `a926cb3d5`;
the candidate uses the WPF 11 version-4 converter strings. Both use main's
version-10 `PresentationCore` assembly identity.

Windows 11 on an Intel Core Ultra 9 185H, .NET SDK 11.0.100, Release, five
warmups and 15 iterations: means ± half the 99.9% confidence interval in ns.
Both versions used BenchmarkDotNet's in-process toolchain. A separate-process
net10 attempt failed to load `WindowsBase` and produced no measurements.

| Lookup | net10 main | net10 candidate | net11 main | net11 candidate |
| --- | ---: | ---: | ---: | ---: |
| InputScope converter | 27.49 ± 4.575 | 23.39 ± 0.133 | 26.96 ± 0.787 | 29.68 ± 2.057 |
| InputScope attribute | 692.67 ± 81.473 | 624.65 ± 5.242 | 730.89 ± 4.130 | 762.48 ± 11.329 |
| InputScopeName converter | 25.43 ± 4.126 | 30.76 ± 1.498 | 25.73 ± 0.171 | 27.71 ± 0.957 |
| InputScopeName attribute | 709.27 ± 68.425 | 736.40 ± 27.811 | 748.70 ± 7.625 | 820.01 ± 26.464 |

The .NET 10 intervals overlap for most cases, and its baseline was variable.
The first .NET 11 candidate intervals were higher. A reverse-order repeat gave
the following results:

| Lookup | net11 candidate repeat | net11 main repeat |
| --- | ---: | ---: |
| InputScope converter | 32.31 ± 1.800 | 32.75 ± 2.031 |
| InputScope attribute | 844.20 ± 82.622 | 774.48 ± 40.863 |
| InputScopeName converter | 27.49 ± 0.671 | 26.66 ± 1.921 |
| InputScopeName attribute | 788.86 ± 34.824 | 706.30 ± 7.477 |

Repeated converter intervals overlap. The `InputScopeName` attribute intervals
remain separated in both runs, but unchanged baseline timings also shifted
substantially. The cause and size of any metadata-lookup regression remain
unresolved; these results do not establish a performance win or explain the
observed difference. Cold converter creation and Linux timing were not measured.

Separate GcVerbose traces on both runtimes sampled reflection-created strings,
attribute records and `TypeConverterAttribute` objects during attribute lookup
for both versions. Some stacks identify `InputScopeBenchmarks.Metadata`; inlined
or missing frames leave other samples attributed only to runtime reflection.
The cached converter traces mainly sampled startup and tracing allocations;
sampling does not prove zero allocations. Weighted totals are not exact bytes
per operation. DotTrace sampling snapshots were collected separately but have
not been inspected for reliable CPU self/inclusive attribution.

A separate .NET 11 sampled-thread-time capture for `InputScopeName` attribute
lookup reported `CustomAttribute.AddCustomAttributes` at 60.79% inclusive and
32.98% exclusive samples in the baseline, and 61.00% inclusive and 34.45%
exclusive in the candidate. These are thread-stack samples, not scheduler-aware
CPU time; the similar stacks do not explain the timing difference.

Raw traces, analyses and dotTrace snapshots are under
`C:/Temp/rpf-inputscope-baseline-1208` and
`C:/Temp/rpf-inputscope-candidate-1208`. Profiler-off reports are under
`C:/Temp/rpf-inputscope-{baseline,candidate-final,candidate-repeat,baseline-repeat}-inproc*`.
The failed subprocess report is under `C:/Temp/rpf-inputscope-baseline-bdn10`.
