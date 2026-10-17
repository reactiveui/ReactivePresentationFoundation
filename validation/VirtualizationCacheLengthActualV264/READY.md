# VirtualizationCacheLength actual-assembly harness V264

## Latest root acceptance — 2026-10-17

The [v284 actual-assembly receipt](../../docs/validation/virtualization-cache-length-2026-10-17/README.md) records strict 17-row metadata parity without owner exemptions, exact replay of all 1,696 frozen observations (531 returns, 1,165 expected throws), and whole-file coverage of 75/75 lines and 60/60 branches. Product, focused runner and launcher builds have zero warnings/errors. The actor includes uncommitted XAML dependencies; this is bounded .NET 10 scope acceptance, not clean-main, all-TFM, Windows-runtime, package or full virtualization-control acceptance.

## Historical preparation and reproduction instructions

The original preparation was source inspection only: its preparing agent performed no product edits, builds, tests, harness executions or git operations. Acceptance and coverage were unmeasured at that preparation stage. The commands below are a fresh-directory reproduction recipe; the latest recorded run used `/workspace/scratch/virtualization-length-v284`.

Original host/caller initial build emitted one MSB3277 assembly conflict warning; no clean-build claim is made. FrozenV264 preserves original complete caller/host output and source/PDB document closures, the original raw capture envelopes and independently compiled official reference PE. Its inventory pin is `f42931bea382bba74dccb15c2440bdb30b5e848e20cec9d5225dedb3ac5601c9`.

One unfiltered TUnit invokes the unchanged official-reference-compiled public `VirtualizationCacheLengthReferenceCalls.Run()` in the actual instrumented PF process. It retains the complete raw result, compares every field and ordered ID against FrozenV264 (only recursive exception `stack` removed in cloned comparison nodes), and requires exactly 1,696 unique ordered IDs, 531 returns and 1,165 throws. No actual-derived expectations.

The launcher requires independent external actor, fixture and runner trees; explicit private actor DLL references in runner deps; pinned complete frozen closure; full-byte/SHA/MVID binding; paired PE/PDB/source checks before and after; recursive before/after inventory equality. During execution only immutable actor/fixture/source hashes and loaded runner paths/MVIDs are checked. Instrumented runner hashes are never checked during collection. Parent-owned live Linux /proc PPID/startticks observations establish actual runner lineage, without assuming launched PID equals runner PID. A 180-second watchdog kills the process tree.

Root first copies the complete final actual product DLL/PDB/dependency closure to a fresh `/workspace/scratch/vcl-v264-actor` directory. It must contain PresentationFramework, PresentationCore, WindowsBase, System.Xaml and System.Windows.Extensions. Never copy official reference assemblies into this actor. After source promotion/freeze, root runs:

```bash
mkdir -p /workspace/scratch/vcl-v264-fixtures
cp -a /workspace/ReactivePresentationFoundation/validation/VirtualizationCacheLengthParityV253/FrozenV264/. /workspace/scratch/vcl-v264-fixtures/
/workspace/toolchains/dotnet/dotnet build /workspace/ReactivePresentationFoundation/validation/VirtualizationCacheLengthActualV264/Focused/Focused.csproj -c Release -p:CandidateDir=/workspace/scratch/vcl-v264-actor -p:FixtureDir=/workspace/scratch/vcl-v264-fixtures -o /workspace/scratch/vcl-v264-runner
/workspace/toolchains/dotnet/dotnet build /workspace/ReactivePresentationFoundation/validation/VirtualizationCacheLengthActualV264/Launcher/Launcher.csproj -c Release -o /workspace/scratch/vcl-v264-launcher
/workspace/toolchains/dotnet/dotnet /workspace/scratch/vcl-v264-launcher/VirtualizationCacheLengthLauncherV264.dll /workspace/scratch/vcl-v264-actor /workspace/scratch/vcl-v264-runner /workspace/scratch/vcl-v264-fixtures /workspace/ReactivePresentationFoundation/validation/VirtualizationCacheLengthActualV264 /workspace/ReactivePresentationFoundation /workspace/scratch/vcl-v264-receipts/coverage --results-directory /workspace/scratch/vcl-v264-results --coverage --coverage-output-format cobertura --coverage-output /workspace/scratch/vcl-v264-results/coverage.cobertura.xml
/workspace/toolchains/dotnet/dotnet run --file /workspace/ReactivePresentationFoundation/validation/VirtualizationCacheLengthActualV264/Coverage/Gate.cs --artifacts-path /workspace/scratch/vcl-v264-gate-build -p:PublishAot=false -p:IsAotCompatible=false -p:EnableTrimAnalyzer=false -p:RestoreSources=/workspace/toolchains/nuget -- /workspace/scratch/vcl-v264-results/coverage.cobertura.xml /workspace/scratch/vcl-v264-actor/PresentationFramework.dll /workspace/scratch/vcl-v264-actor/PresentationFramework.pdb /workspace/ReactivePresentationFoundation /workspace/ReactivePresentationFoundation/validation/VirtualizationCacheLengthActualV264 /workspace/scratch/vcl-v264-receipts/gate.json
```

Use unused external paths for each attempt. No filters, coverage settings, exclusions, private product calls, or caller rebuilds. Retain all raw receipts, stdout/stderr, candidate rows, differences, process-tree proof, full unfiltered Cobertura and gate receipt. Coverage requires >=98% lines AND branches globally and separately for each whole new file. Actual paired PE/PDB source checksums and every visible sequence-point start line must be represented. This harness supplies no public-metadata, analyzer or regression acceptance claim.
