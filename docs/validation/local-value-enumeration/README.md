# Local-value enumeration validation

This record concerns a guarded enumeration overlay on base commit `d2dee01a4a0b3a2f81f9ae2dee4faeb3445910b8` in an isolated shared Git clone. It validates the portable API and the recorded Linux managed combinations. It does not establish full WPF behavior or cross-platform parity.

All admitted TUnit runs pass: WindowsBase 106/106 on each of .NET 8, 9, 10 and 11; Presentation 955/955 and Core 27/27 on .NET 10. That is 1,406 selected passing cases with zero failed/skipped cases, including 49 enumeration-specific cases across the scoped runs. The portable binary probe is separate from these TUnit totals. Presentation 8/9/11 suites were not repeated for this isolated prerequisite; the subsequent cumulative feature admission owns broader regression validation.

The [completion ledger](records/completion-ledger.json) admits eleven strict repository project builds: six test projects across the selected targets, four facade builds, and the optional .NET 10 probe build. The [source closure check](records/source-closure-check.log) verifies the unchanged feature matrix inputs before and after execution. Standalone metadata/binary fixture helpers are recorded separately from repository analyzer builds. `tools/` preserves the C# helper source and original pinned environment paths as an execution snapshot. Reproduction commands appear below.

The twelve WindowsBase feature cases cover local property/value identity, explicit null and read-only assignments, exclusion of default/style/template/inherited/trigger/sentinel origins, effective-read avoidance, typed and boxed traversal boundaries, reset, independent cursor positions, mutation snapshots, mutable-owner thread rejection, frozen foreign-thread capture, and captured payload/owner lifetimes under actual collection. The Presentation case attaches real animation clocks and verifies that animation flags preserve assigned local bases without creating local origins on unassigned owners. Entry hashing avoids user payload hash callbacks; typed equality is verified through the explicitly implemented interfaces.

A standalone fixture compiled against cached Microsoft WPF 10.0.13 reference metadata passes on the portable .NET 10 implementation through the repaired `WindowsBase` facade, including snapshot traversal after clearing the owner property. The same fixture fails with `TypeLoadException` for `System.Windows.LocalValueEnumerator` when the historical baseline facade is substituted. Its binary hash is recorded; that baseline binary is not relabeled as a current-source build. The positive test executes RPF, not the Microsoft WPF runtime. Both new structs have additive facade forwarders.

Independent metadata inspection uses only reference assembly public declarations from Microsoft.WindowsDesktop.App.Ref 8.0.31, 9.0.20, 10.0.13 and 11.0.0-rc.1.26425.128. The scoped public member signatures and base/interface shapes are identical across these WPF references. The RPF method/type member signatures match the scoped WPF signatures; two explicit `IEquatable<T>` interfaces extend RPF's shape to satisfy strict CA1066 analysis. The normalized member-only maps have SHA256 `bfebfd7f05944d18647ed0f2883214704812f0c22e39114a4161710fdfac2996`. This check does not establish native equality, nullability, custom-attribute or runtime behavior parity.

Every admitted repository build keeps warning-as-error and analyzer execution enabled. No project/analyzer severity is weakened. The existing, single `FreezableRetentionTests.CollectOwners` GC suppression is preserved unchanged while the helper is made internal and reused; no new suppression is introduced. The measurement project passes a strict .NET 10 build after source-only proposal repairs; root's actual allocation observations are recorded below.

Raw negative evidence remains in `records/`: the initial TSV-null guard helper stopped before applying the stage, and an outer shell continued a baseline build. The baseline API map and zero-test filtered run are excluded from feature evidence. The subsequent true source proposal failed six production analyzer diagnostics; the repaired production built, while the staged fixtures failed 25 diagnostics. A further fixture repair failed three remaining diagnostics before the final source passed. The optional benchmark source failed nine diagnostics and then one remaining diagnostic before its final strict build. The first standalone WPF-reference fixture build reported a framework-facade conflict; its repaired project removes the redundant .NETCore WindowsBase facade before reference resolution and builds with `--warnaserror`, zero warnings/errors. No negative or incomplete log is treated as a passing final gate.

The exact source maps, reference assembly input hashes, public API maps, build/test exit files, runtime information and binary input hashes are preserved. The before/after feature matrix map includes 1,099 paths covering source, schema/generator inputs, configuration and test fixtures. The separate optional benchmark and WindowsBase facade scopes have their own guarded final sources and build records. Actual runs use Linux x64 with SDK 11.0.100-rc.2.26504.105 and the installed runtime versions recorded below. No native desktop, physical device, Windows or macOS execution is claimed.

| Managed target | Runtime used | Scope |
| --- | --- | --- |
| net8.0 | 8.0.31 | WindowsBase tests and facade build |
| net9.0 | 9.0.20 | WindowsBase tests and facade build |
| net10.0 | 10.0.12 | WindowsBase, Core and Presentation tests; facade, optional probe and standalone binary fixture |
| net11.0 | 11.0.0-rc.2.26504.105 | WindowsBase tests and facade build |

Enumeration exposes the same resolved local assignments as current portable `ReadLocalValue`. Native WPF expression identities, arbitrary binding behavior and `SetCurrentValue` integration remain separate limitations. Entry equality is the documented reference-identity policy; cursor hashing uses immutable snapshot identity, permitting collisions across cursor positions. See the [feature contract](../../local-value-enumeration.md).

Admission onto main `17fddb580d29804659fcf8bdc169c9741daab2a6` preserves this d2-overlay execution history. That native-window publication changes four native source files plus README/documentation; the managed source, project, schema and generator inputs relevant to this feature are unchanged between d2 and 17fddb5. Current original/proposal guards were checked against 17fddb5, and the README addition was rebased while preserving the Linux native-window paragraph and all preceding content. Source equivalence does not relabel the historical four-framework results as execution on 17fddb5.

Root independently replayed the already-built validated WindowsBase .NET 10 output: 106/106 passed, zero failures/skips, exit 0. The genuine WPF-reference-metadata-compiled binary fixture also passed through both portable facade forwards and traversed its preserved snapshot. Before/after source checks verified all 1,099 entries, and runtime guards also passed unchanged. Root reviewed the scoped struct API, equality, thread and GC implementation. The [root scope receipt](records/root-replay/scope.json), [test stdout](records/root-replay/windowsbase-net10-tests.stdout.log), [test stderr](records/root-replay/windowsbase-net10-tests.stderr.log) and [binary stdout](records/root-replay/wpf-reference-binary.stdout.log) preserve this separate evidence. The stderr records the deprecated `--no-progress` runner option. This replay used the existing d2 strict-build outputs with managed-source equivalence to the 17fddb5 candidate; it was not a new build on 17fddb5.

Root also ran the actual snapshot benchmark in one quiescent Linux x64 .NET 10 process, exit 0. It completed 336 batches (337 CSV lines), with every checksum independently verified. Seven warmed samples at each of four style-only counts (0, 1, 16, 128) produced identical executing-thread managed loop allocations:

| Local assignments | Capture: bytes/operation | Capture and traverse: bytes/operation | Traverse captured: bytes/operation |
| --- | ---: | ---: | ---: |
| 0 | 0 | 0 | 0 |
| 1 | 40 | 40 | 0 |
| 16 | 280 | 280 | 0 |
| 128 | 2,072 | 2,072 | 0 |

The [raw CSV](records/root-benchmark/benchmark.csv.txt), [final summary](records/root-benchmark/benchmark-summary-final.json) and [benchmark scope receipt](records/root-benchmark/scope.json) preserve the observations. Fifteen runtime and five source guards passed before/after; process checks found zero builders or GUI workloads before/after, following build-server shutdown. The measured loop excludes setup, validation, delegate creation and output; delegate invocation and checksum accumulation remain included. No forced GC was used. These are not process-wide, retained or native allocation measurements. The summary computes true even-sized medians over 28 batch means per workload/local count and retains minimum/maximum timings. Timing spread includes tiering/runtime effects, so this one-process run establishes no speed ranking, WPF comparison or other-OS result. The new API has no earlier WPF/before-change benchmark baseline in this record.

Evidence publication retains the original bytes under supported names: `.exit-code.txt` for exit records, `.jsonl.txt` for the raw line-delimited gate rows, and `.json.normalized.txt` for raw normalized API maps. The [gate rows](records/admitted-gates.jsonl.txt) and [normalized WPF](records/wpf-net10.0-api.json.normalized.txt)/[RPF](records/rpf-net10-api.json.normalized.txt) maps preserve their original hashes. Historical raw logs retain the names used during execution. No shell script is published with this feature.

To reproduce the repository gates, use the selected SDK, restore/build each project with the strict repository settings, then run its built test assembly. Run WindowsBase on net8.0, net9.0, net10.0 and net11.0; run Core and Presentation on net10.0 for this scope. For example:

```text
dotnet build tests/RPF.WindowsBase.Tests/RPF.WindowsBase.Tests.csproj -c Release -p:TargetFramework=net10.0 -p:TreatWarningsAsErrors=true -p:RunAnalyzers=true -p:EnableNETAnalyzers=true -m:1 -nodeReuse:false
dotnet tests/RPF.WindowsBase.Tests/bin/Release/net10.0/RPF.WindowsBase.Tests.dll --timeout 4m --progress off --output Detailed
```

Build the WindowsBase facade on each of those four targets. The measurement project has separate [execution instructions](../../../benchmarks/RPF.LocalValueEnumeration.Benchmarks/README.md) and the scoped actual observations above. Retain all build/test/measurement logs, actual runtime/source hashes and exit codes with any reproduction.
