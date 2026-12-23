# Explicit font collection order

Windows Desktop 11.0.0 enumerates physical families of an explicit font folder in the order of their first file in the collection. A controlled folder had a.ttf naming Z Family, b.ttf naming A Family, d.ttf naming B Family and z.ttf naming another A Family face. WPF returned Z Family before A Family before B Family. The candidate retains this order in source catalogs. Installed collection ordering remains open.

The same experiment revealed further work. WPF splits an unsupported Duplicate face name into a family named A Family Duplicate and adds simulated bold and oblique typefaces. The candidate does not yet reproduce these behaviors. The Fonts inventory entry stays open.

The public regression creates three families whose names run against their file order. All ten SystemFontCollectionTests passed on Windows x64 and Fedora 45 x64 Release net11.0 with no skips. macOS has not been verified. The class coverage reported by MTP for SystemFontCatalog is 76.71% lines and 58.18% branches.

ExplicitFontCatalogBenchmarks measures Fonts.GetFontFamilies over the controlled five-file folder. Set RPF_FONT_BENCHMARK_DIRECTORY to that folder. It includes catalog construction and the public collection. The baseline is main 936d8536 with the identical benchmark binary.

Separate EventPipe CpuSampling and GcVerbose runs exercised 20,000 enumerations on .NET 10 and .NET 11. Filtered inclusive/self sample counts were 2114/5 baseline and 2162/6 updated on .NET 10, and 2015/13 and 1623/9 on .NET 11. Most cost lies below the resolver. Sampled allocation totals attributed to GetLocationCatalog were approximately 50.9 versus 51.6 MB of String and 35.0 versus 36.7 MB of Char[] on .NET 10, and 51.9 versus 53.6 MB of String and 21.6 versus 21.8 MB of Char[] on .NET 11. These are sampling estimates for the entire workload, not per-call counts. The ordering change retains no new long-lived objects. Paths and font descriptors still allocate during collection construction. No zero-allocation claim is made. Raw traces and scratch comparisons are outside the repository under the task scratch directory.

On the same Windows x64 machine, Release in-process BenchmarkDotNet with six warmups and 18 iterations measured 149.3 ± 2.54 microseconds baseline and 145.3 ± 1.66 updated on .NET 10. On .NET 11 it measured 150.2 ± 2.77 and 154.8 ± 6.05 microseconds. Error is half the 99.9% confidence interval. Intervals overlap on both runtimes. A concurrent Fedora compilation can add host load, so the timings are inconclusive and establish no performance improvement or regression.

## Legacy subfamily identity normalization

The current candidate preserves distinctive legacy subfamily words in physical family identities. On Windows Desktop 11.0.0, a lone legacy face named Duplicate or Display belongs to A Family Duplicate or A Family Display, rather than A Family. This applies without a colliding regular face. Recognized English weight, width and slope words at the edges are removed; Bold Display, Display Bold and Duplicate Italic retain Display, Display and Duplicate respectively. Foo-Bold retains Foo, while FooBold and the two spaces in Foo  Bar are preserved. Explicit WWS and typographic family names retain their existing precedence.

Sixteen focused TUnit cases passed on Windows x64 and Fedora 45 x64 Release net11.0 without skips; the Windows font regression filter passed 253 cases without skips. The production and test build passed with zero warnings and errors. MTP inspected the resulting coverage report. This bounded parser does not certify arbitrary internal style-word combinations, other language vocabularies, installed collection order or macOS. The Fonts inventory entry must remain open. EnumerateFamilyNames extends the explicit catalog benchmark through the public localized-name entry point; separate timing and allocation evidence is required before assessing its performance.

## Legacy identity performance evidence (Windows)

The Release comparison uses baseline 963d4219 and candidate ff370bcb, with the same ExplicitFontCatalogBenchmarks source (including EnumerateFamilyNames) and the five-file Duplicate fixture under the external scratch folder. BenchmarkDotNet ran in process on Windows x64, .NET 10.0 and 11.0, with six warmups and eighteen measured iterations. Catalog construction and localized-name lookup remain inside each operation. The final timed runs followed all profiling, with profilers off. Error below is half the 99.9% confidence interval, in microseconds.

| Runtime | Entry point | Baseline mean ± error | Candidate mean ± error |
| --- | --- | --- | --- |
| .NET 10 | EnumerateFamilies | 218.1 ± 42.61 | 284.2 ± 37.94 |
| .NET 10 | EnumerateFamilyNames | 708.0 ± 56.66 | 960.9 ± 127.94 |
| .NET 11 | EnumerateFamilies | 173.3 ± 25.43 | 158.4 ± 9.02 |
| .NET 11 | EnumerateFamilyNames | 1018.8 ± 301.24 | 1287.2 ± 298.94 |

Intervals overlap except for .NET 10 localized-name enumeration. That workload takes longer in this run, but now resolves four physical families instead of three, so the operation performs additional contract-required work. Host load and wide intervals limit attribution. This is no performance improvement claim; the .NET 11 comparison and catalog comparison are inconclusive.

Separate EventPipe captures repeated the public localized-name operation 20,000 times for each version and runtime. GcVerbose allocation ticks, attributed to the nearest media call site, sampled approximately 184.2 versus 223.2 MB of String at FontLocationSources.GetDirectoryFiles and 106.4 versus 138.8 MB of String plus 143.6 versus 183.1 MB of Char[] at SystemFontResolver.GetLocationCatalog on .NET 10. On .NET 11 these sites sampled 181.5 versus 236.1 MB, 107.0 versus 138.1 MB, and 86.0 versus 98.4 MB respectively. These totals cover the repeated operation, not one call; setup and unrelated runtime allocations are excluded by requiring an RPF media stack. FamilyNames dictionaries, arrays and identity strings also remain allocated. Additional family resolution necessarily revisits directory and catalog construction. No zero-allocation claim is made.

The candidate .NET 11 trace additionally sampled about 15.9 MB of UriFormatException attributed to FontFamilyIdentity.Canonicalize and 1.28 MB to CanonicalReference.Create. Alternatives and a fix have not been measured; these findings require follow-up before performance acceptance. No production suppression or workaround was introduced.

The installed Windows dotnet-trace does not expose a CPU scheduler sampling collector. Explicit Microsoft-DotNETCore-SampleProfiler EventPipe captures yielded media inclusive/self stack sample counts of 15659/19 versus 16477/26 on .NET 10 and 12136/220 versus 17890/367 on .NET 11. These are managed sampled-thread observations, including possible waits, not measured CPU self/inclusive time; they do not identify a proven CPU bottleneck. CPU-only attribution remains incomplete. CPU-provider and allocation captures used separate processes, with some concurrent host activity; final timings were rerun after both completed.

Raw traces, analyzer source, logs and final BenchmarkDotNet reports are outside the repository at C:/Temp/rpf-family170-perf. The baseline scratch checkout is C:/Temp/rpf-family170-baseline. Measurements cover Windows only; Linux and macOS performance remains unverified. The benchmark source blank-line fix passes the repository analyzers; both Release benchmark target builds completed with zero warnings and errors.
