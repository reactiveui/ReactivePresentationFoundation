# Alignment enum box cache: separate optimization candidate

This candidate layers one product-file change over the immutable content-alignment feature. The feature manifest is `/tmp/rpf-content-alignment-feature-stage/manifest.json`, SHA-256 `4a05d1e38d02e188471251959004d786b90eb3183aed54902d9f7552ac9ee4a7`. That feature's 80 paths remain unchanged. Current-main composition is a separate root review; this clone retains the historical c712 base plus the recorded Header/Casing prerequisites.

`Control.ContentAlignment.cs` retains eight immutable boxed enum values in static fields. The CLR setters reuse the matching box for every defined alignment value. Undefined enum values still pass their original boxed enum to normal dependency-property validation. Direct `SetValue`, metadata, getters, layout, bindings, events, and instance fields are unchanged.

For the usual x64 managed object layout, eight boxed four-byte enums require approximately 192 bytes of managed objects (24 bytes each), retained for the type lifetime, plus eight 8-byte static references (64 bytes). This is a layout-based cost model, not an isolated measurement of type initialization or runtime metadata. There is no per-instance cache. The warmed measurements exclude type initialization; they do not measure cold startup.

## Actual checks

All commands used SDK 11 RC2 and .NET 10.0.12 on Linux x64. Strict builds enabled analyzers and warnings as errors without severity changes or suppressions; both builds finished with zero warnings and errors.

| Check | Actual result |
| --- | --- |
| Candidate Presentation suite | 984 passed, 0 failed/skipped |
| Candidate focused alignment tests | 29 passed |
| Same focused test assembly with guarded uncached feature Framework DLL | 29 passed |
| Observer source guards | Same three source files as immutable feature |
| Cached layout allocation, three fresh processes | 0 B / operation in every process |
| Change both public properties and perform layout, three fresh processes | 0 B / operation in every process |
| Preserved uncached observation, same source and 4096 operations per process | 48 B / two-axis change in every process |
| Final child geometry in all six observations | (80, 80, 20, 20) |

The new two tests exercise all eight defined values, repeated assignments, actual child arrangement, live binding updates, observer values/counts, local enum types, clearing values, and four undefined integer representatives per axis through both CLR and direct dependency-property setters. The original 27 alignment cases also pass with each assembly, including owner-thread enforcement, custom-template independence, styles, replacement and reentrant lifetime behavior.

The original three changing-loop times were 18.296, 17.360 and 17.924 ms per 4096 operations. The candidate times were 68.277, 32.111 and 43.650 ms. Header/Menu C# compilers and Dashboard native/consumer builds overlapped the candidate run. Workers held new heavy work for the short observation; already-running jobs were recorded in the process snapshots. These timings are diagnostic and incomparable; this receipt establishes the allocation reduction and behavioral checks, not a speed improvement or an absence of throughput regression. No physical desktop, FPS, native host, packaged SDK, Microsoft WPF runtime, Windows/macOS or other framework target was exercised for this optimization.

## Reproduction

From the clone root, source `/workspace/setup/activate.sh`. Build each project with these flags:

```text
-c Release -f net10.0 -p:TargetFrameworks=net10.0 -p:TreatWarningsAsErrors=true -p:RunAnalyzers=true -p:EnableNETAnalyzers=true -p:UseSharedCompilation=false -p:RuntimeIdentifier=linux-x64 -p:AppendRuntimeIdentifierToOutputPath=false --disable-build-servers -m:1 -nodeReuse:false
```

Build `tests/RPF.Presentation.Tests/RPF.Presentation.Tests.csproj`, then run:

```text
dotnet tests/RPF.Presentation.Tests/bin/Release/net10.0/RPF.Presentation.Tests.dll
dotnet tests/RPF.Presentation.Tests/bin/Release/net10.0/RPF.Presentation.Tests.dll --treenode-filter '/*/*/ControlContentAlignment*/*'
```

The uncached comparison copied the same test runtime into `/tmp/rpf-content-alignment-box-cache-baseline-host` and replaced only `PresentationFramework.dll` with the preserved fixture assembly whose hash matches the frozen feature's consumer-runtime receipt. `comparison-runtime-before.json` records both exact assemblies and the test runtime files. No live binaries or frozen feature files were overwritten.

Build `benchmarks/RPF.ContentAlignment.Measurements/RPF.ContentAlignment.Measurements.csproj` with the same flags, then launch its `bin/Release/net10.0/RPF.ContentAlignment.Measurements.dll` with `dotnet` in three separate processes. Copy `measurement.json` after each process. The unchanged observer warms 256 alternating layouts, then measures 4096 unchanged layouts followed by 4096 actual two-axis property changes with `Measure` and `Arrange` on the owner thread. Raw outputs, exit codes, source/runtime guards and process snapshots are retained beside this README. Empty `.log` files are actual empty stdout/stderr; each exit-code receipt is zero.
