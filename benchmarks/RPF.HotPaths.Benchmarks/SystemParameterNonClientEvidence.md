# Nonclient dimension evidence (2026-12-23)

Nine public SystemParameters dimensions now read SPI_GETNONCLIENTMETRICS through the existing platform cache. The byte buffer is bounded stack storage; the existing double[], long[] and bool[] metric caches grow from 70 to 79 bounded slots at cache/source initialization to retain the nine added dimensions; portable defaults remain the fallback when the platform does not supply a field. The additive SystemMetric entries allow hosts to provide the same dimensions.

The [pinned WPF 11 source](https://raw.githubusercontent.com/dotnet/wpf/v11.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/SystemParameters.cs) maps these properties to NONCLIENTMETRICSW fields and converts pixels with system DPI. A scratch native oracle independently marshaled the Unicode structure, verified its 504-byte size and the offsets below, then compared native conversion with genuine WPF 11.0.0 and the changed RPF production assembly. All nine matched at the host's 96 DPI. TUnit separately tests 144-DPI conversion and unknown-DPI fallback; native high-DPI verification remains unperformed.

| Property | Byte offset | Native/WPF/RPF value at 96 DPI |
| --- | ---: | ---: |
| BorderWidth | 4 | 1 |
| ScrollWidth | 8 | 17 |
| ScrollHeight | 12 | 17 |
| CaptionWidth | 16 | 36 |
| CaptionHeight | 20 | 22 |
| SmallCaptionWidth | 116 | 22 |
| SmallCaptionHeight | 120 | 22 |
| MenuWidth | 216 | 19 |
| MenuHeight | 220 | 19 |

CaptionHeight is distinct from the separately verified WindowCaptionHeight value of 23. TUnit also covers truncated buffers and uint.MaxValue offsets. Windows Release net10.0 and net11.0 mapping 24/provider 12 cases passed without skips. Fedora 45 net11.0 mapping 24/provider 12 cases passed without skips. Broader Windows net11.0 mapping, parameter/resource/surface, Linux metric snapshot/source and shell suites passed 67 unique cases without skips. Windows builds passed with no warnings. macOS and Native AOT were not verified.

The BDN ReadNonClientDimensions workload includes all nine public getters inside the measured operation. Release, Core Ultra 9 185H, Windows 11 26300.9974, Concurrent Workstation GC, BenchmarkDotNet 0.15.8 in-process, six warmups, eighteen 300ms iterations:

| Runtime | Unchanged baseline mean ±99.9% error | Changed mean ±99.9% error |
| --- | --- | --- |
| net10.0 | 0.1704 ±0.0928 ns | 249.2 ±7.99 ns |
| net11.0 | 0.0690 ±0.0690 ns | 159.6 ±4.25 ns |

The baseline constant getters fold to a constant result and report ZeroMeasurement, so ratios are meaningless. The added measured cache cost obtains native values. Concurrent host work limits comparison precision; no optimization win is claimed. Native calls happen on cache misses and periodic refreshes; these warm-cache timings do not isolate their cost.

Separate EventPipe GcVerbose baseline/changed traces on both runtimes contain no sampled allocations attributable to System.Windows call sites. Millions of getter calls were repeated during collection. This does not prove zero allocation, and harness/setup costs are outside the operation. Separate net11.0 sampled-thread-time captures found baseline 44,106 total samples with zero System.Windows inclusive/self samples, versus changed 41,311 total/4,706 inclusive/4,546 self samples (about 47.06/45.46 seconds at 100Hz using the broad framework filter). This aggregate includes initialization and does not establish a specific bottleneck. Profilers were off for timed comparisons.

Raw traces and timing outputs are outside the repository in the user's temporary directory with metrics165-ncm prefixes. Native comparison captures and coverage are under ignored artifacts/metrics165. The temporary oracle was not added to the repository. API inventory totals remain unchanged because portable dimensions and other SystemParameters work remain open.
