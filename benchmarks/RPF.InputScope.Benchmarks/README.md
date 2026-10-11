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

## Balanced fresh-process follow-up

On the same Windows host, eight fresh processes per runtime loaded the actual
baseline and candidate assemblies in a collectible `AssemblyLoadContext` in
balanced ABBA/BAAB order. Each process verified the complete converter string
and version-10 assembly identity, warmed both lookups and alternated 12 rounds
of 50,000 lookups. An unchanged `ContentPropertyAttribute` on the same type was
measured as a control. Neither affinity nor CPU frequency was fixed. This is a
supplementary experiment, not a replacement for the BenchmarkDotNet comparison:
the isolated load context and control attribute differ from the original setup.

Using the four adjacent baseline/candidate launch pairs, the mean candidate
minus baseline was **64.7 ± 74.9 ns** on .NET 10 and **−0.9 ± 122.4 ns** on
.NET 11 (95% t intervals over four launch pairs). For the converter/control
ratio, the paired differences were **−0.008 ± 0.070** and **−0.049 ± 0.083**,
respectively. Each launch's warmed thread-local counter reported 656 bytes per
converter-attribute lookup for both versions and both runtimes; the counters
do not include allocations on other threads. The intervals overlap zero and are
wide, so they do not establish equivalence or explain the earlier timing gap.

The .NET 10 baseline and candidate `PresentationCore.dll` SHA-256 values were
`E43F84ADDA0790D53072BA3970249DC3E583E8E5E2F002282D6ABAAB8B804070` and
`D33791A55DD04545F27E694CEABC95A09DF4456E8ED17A6174A7739736D524D6`;
the .NET 11 values were
`27388196D361C151EDE2A6E65E5155B9597519850123E77C5E6D595F09EB6E15` and
`32D73954610403D150E96350FB8AD599F42D67A0597E5C4AF4919CE061A65490`.
Within each runtime, the compared `WindowsBase.dll` and `System.Xaml.dll`
hashes matched. The runner, binaries and per-round CSVs are retained under
`C:/Temp/rpf-inputscope-paired-*-1208`.

Raw traces, analyses and dotTrace snapshots are under
`C:/Temp/rpf-inputscope-baseline-1208` and
`C:/Temp/rpf-inputscope-candidate-1208`. Profiler-off reports are under
`C:/Temp/rpf-inputscope-{baseline,candidate-final,candidate-repeat,baseline-repeat}-inproc*`.
The failed subprocess report is under `C:/Temp/rpf-inputscope-baseline-bdn10`.
