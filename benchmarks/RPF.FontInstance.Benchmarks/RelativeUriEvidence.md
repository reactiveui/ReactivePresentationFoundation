# Font family relative URI allocation evidence

On 23 December 2026, Windows x64 Release baseline e9ebf0bd and the candidate used the same four-family, five-file fixture at `%TEMP%/rpf-fonts163/fonts` and the existing `ExplicitFontCatalogBenchmarks` public entry points. Private copies of the benchmark executable ran sequentially with profilers off, six warmups and 18 measured iterations, workstation GC. Production work remains inside each measured operation.

| Runtime | Operation | Baseline mean +/- error (us) | Changed mean +/- error (us) |
| --- | --- | --- | --- |
| net10.0 | EnumerateFamilies | 164.6 +/- 15.26 | 159.5 +/- 8.72 |
| net10.0 | EnumerateFamilyNames | 807.5 +/- 70.13 | 830.4 +/- 81.16 |
| net11.0 | EnumerateFamilies | 156.9 +/- 12.40 | 156.7 +/- 10.68 |
| net11.0 | EnumerateFamilyNames | 827.6 +/- 52.52 | 796.4 +/- 57.45 |

Every pair overlaps: timing is inconclusive. Error is BenchmarkDotNet's reported 99.9% confidence interval. Earlier exploratory passes overlapped builds/profiles and are excluded.

Separate EventPipe GcVerbose captures repeated the real enumeration plus FamilyNames operation 20,000 times. On net11.0, sampled UriFormatException bytes attributed to the nearest RPF call site were 15,351,760 in FontFamilyIdentity.Canonicalize and 1,491,120 in CanonicalReference.Create in the baseline; neither exception attribution appeared in the candidate capture. Net10.0 sampled neither attribution in either capture. These are sampled bytes over the entire driver, not exact bytes per operation. Setup is outside the loop but included in the capture; the repeated canonicalization sites belong to the measured operation. Strings, URI objects, lists and arrays remain allocated; there is no zero-allocation claim. RelativeOrAbsolute parsing retains a relative Uri object before base resolution, avoiding the absolute-only parser's failure exception while preserving absolute file acceptance and base URI rules. Skipping URI parsing entirely would require duplicating platform URI grammar and was not chosen.

Separate EventPipe SampleProfiler captures contained baseline/changed total samples 13,955/13,133 on net10 and 8,709/8,290 on net11. Nearest RPF inclusive samples were 13,903/13,077 and 8,662/8,248; top-frame self samples were 17/15 and 146/161. These are whole workload sample counts, not an attribution of a CPU bottleneck or timing evidence.

All 22 FontFamilyIdentityTests TUnit cases passed without skips on Windows net10.0/net11.0 and Fedora 45 net11.0, including a normalized relative path argument. Windows net11 coverage was collected and inspected through Mtpunittestmcp. macOS and Native AOT were not verified. This preserves existing API inventory status and makes no new parity claim.

Raw logs, traces, copied assemblies and the reused one-off reader are outside the repository under `C:/Temp/rpf-uri172-perf` (reader from `C:/Temp/rpf-family170-perf`).