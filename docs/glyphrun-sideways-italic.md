# Sideways italic TrueType outlines

On Windows x64, Microsoft.WindowsDesktop.App 11.0.0, a native WPF console probe read the self-authored `ControlledTrueTypeFont` triangle with `ItalicSimulation`, glyph 1, rendering size 1000, sideways positioning, zero baseline and offsets.

| Horizontal bearing | Native polygon vertices | Native bounds |
| --- | --- | --- |
| 50 | `(851.9375,-150)`, `(716,250)`, `(116,250)` | `(116,-150,735.9375,400)` |
| 120 | `(875.734375,-220)`, `(739.796875,180)`, `(139.796875,180)` | `(139.796875,-220,735.9375,400)` |

The upright triangle retains bounds `(bearing,-600,400,600)`. Rotating the upright simulated outline gives a different sideways shape. A final floating-point matrix shear also misses the observed origin adjustment. The implementation shears assembled real points in design units before implied points and cubic conversion. It rounds the point displacement and horizontal-origin displacement independently to 1/64, and floors the shear of half the horizontal advance to whole design units. Existing float scaling and run placement then apply. Sideways outlines have a separate bounded per-face cache to prevent upright and sideways simulations from sharing entries.

The two native cases are regression tests in `GlyphRunGeometryTests`. This evidence covers those TrueType triangles. It does not establish parity for composite or quadratic outlines, variable fonts, extreme coordinates, CFF/CFF2, or bold italic simulations. Bold simulations and CFF outlines retain their existing implementation. No inventory entry is removed.

Native probe sources and captures are temporary artifacts outside the repository (`%TEMP%/glyph166-native`). The completed probe is recorded in `validation/COHORTS.md`; no validation harness is retained in the repository.

## Verification and performance

Windows and Fedora 45, .NET 10 and .NET 11: all 18 `GlyphRunGeometryTests` passed with no skips. MTP coverage inspection reports `GlyphRun.BuildGeometry` at 100% line and branch coverage for this focused run. This is method coverage, not complete font-format or geometry coverage.

The broader Windows .NET 11 GlyphTypeface run passed 2,627 cases and failed one concurrency-sensitive shared-font identity assertion. That assertion passed alone on rerun (1/1). No assertion was suppressed and the cache loader was not changed. macOS was not compiled or run.

### Timing

BenchmarkDotNet 0.15.8, Windows 11 x64 (26300.9974), Intel Core Ultra 9 185H, concurrent workstation GC, Release, in-process emit toolchain, three warmups and eight requested iterations. Workload: `GlyphRunOutlineBenchmarks.RunGeometry`, including the complete `BuildGeometry` operation over 16 or 64 glyphs from Arial. The unchanged production source and candidate ran in the same session with identical workload source. The final timing pass ran with profilers off. Earlier exploratory passes are not used below. Error is the BenchmarkDotNet 99.9% confidence half-width, milliseconds.

| Runtime | Glyphs | Sideways italic | Baseline mean +/- error | Changed mean +/- error |
| --- | ---: | --- | ---: | ---: |
| .NET 10.0.15 | 16 | No | 4.755 +/- 1.109 | 4.259 +/- 0.2847 |
| .NET 10.0.15 | 16 | Yes | 5.141 +/- 1.339 | 5.362 +/- 2.5527 |
| .NET 10.0.15 | 64 | No | 33.013 +/- 14.572 | 26.983 +/- 3.0644 |
| .NET 10.0.15 | 64 | Yes | 39.318 +/- 18.958 | 35.972 +/- 7.4466 |
| .NET 11.0.0 | 16 | No | 3.943 +/- 0.1968 | 4.044 +/- 1.5118 |
| .NET 11.0.0 | 16 | Yes | 3.860 +/- 0.1757 | 4.029 +/- 0.2224 |
| .NET 11.0.0 | 64 | No | 24.033 +/- 2.8136 | 24.851 +/- 1.4796 |
| .NET 11.0.0 | 64 | Yes | 24.396 +/- 1.6441 | 28.217 +/- 2.8789 |

Every paired interval overlaps. Timing is inconclusive; no speedup or regression is established. Machine activity and the wide intervals limit sensitivity. Reports and logs are under `%TEMP%/glyph166-perf/timed-{baseline,changed}-net{10,11}.0` outside the repository.

### CPU and allocation audit

Separate .NET 11 EventPipe captures used `Microsoft-DotNETCore-SampleProfiler` and `GcVerbose` around the real 64-glyph sideways italic workload: initialization, 50 warmup calls, then 2,000 further `BuildGeometry` calls. Raw baseline and changed traces are `%TEMP%/glyph166-perf/{baseline,changed}.nettrace`. A temporary TraceEvent reader inspected allocation types and the nearest RPF stack frame. Totals include initialization and harness work, and are not exact steady-state allocation counts.

| Observation | Baseline | Changed |
| --- | ---: | ---: |
| Allocation samples | 428,457 | 408,266 |
| Sampled allocation bytes, all stacks | 45,667,423,728 | 43,516,510,736 |
| Sampled `Int32[]` bytes nearest `LineSegment` constructor | 1,754,416,200 | 1,633,513,496 |
| Sampled effective-value dictionary entry-array bytes nearest `LineSegment` constructor | 1,646,775,720 | 1,580,397,664 |
| Sampled `LocalValueEntry[]` bytes nearest `PathSegmentCollection.OnInheritanceContextChangedCore` | 1,450,044,912 | 1,362,448,408 |
| CPU sample events | 26,807 | 30,089 |
| CPU samples whose nearest RPF frame is `LineSegment` constructor | 8,080 | 9,166 |

These are sampled bytes and stack counts, not retained heap or calibrated self/inclusive CPU times. No CPU bottleneck or allocation reduction is concluded from them. Selected production allocations are attributed separately above; unclassified setup/harness stacks are included only in the overall totals. No claim of zero allocations is made. `BuildGeometry` still creates independently owned mutable geometries, normalizes them and wires dependency-object state. Sharing or pooling those returned objects would violate ownership; replacing normalization and dependency-object wiring is outside this geometry correction and was not measured as an alternative.

Cold sideways decoding retains the existing real-point callback pattern (a closure and delegate per decoded glyph) and adds a bounded per-face cache object; repeated reads reuse cached frozen outlines, while the public result remains a new geometry. Exact cold allocation sizes and setup-versus-warmup byte totals were not resolved. This audit therefore establishes that allocations remain, rather than proving an allocation budget or Native AOT support.
