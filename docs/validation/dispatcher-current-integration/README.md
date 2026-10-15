# Dispatcher API A: canonical-parent integration

This validates only the nullable-correct API feature over parent `990090c4b1ae26272dd070d9a23b593b48fa8318`. Its authoritative input is `api-feature-nullable.patch`, SHA-256 `f67eeb0c5ffd67fbf4d0ff2d231bd700ee4f7d45be60d2388b72389147cc5ee5`. The separate lock-allocation optimization is not applied. The parent was checked out in a detached worktree and remained current after a locked, public, fast-forward-only pull. Root's unrelated dirty dependency-property work was not imported.

The feature adds the nonsealed `DispatcherOperation<TResult>`, three `Func<TResult>` `InvokeAsync` overloads, actual dispatcher ownership, protected virtual dispatch, one shared typed/base completion task, synchronous owner/nested and foreign waiting, token-preserving cancellation, and cancellation-registration cleanup. The status literals are `Pending=0`, `Aborted=1`, `Completed=2`, `Executing=3`. Fresh WindowsBase, presentation, and Skia test actors were compiled against these literals; old RPF consumer binaries embedding the swapped constants must rebuild.

## Composition and provenance

The original worker predates the parent's dispatcher-lifetime scopes. A three-way merge retained the parent's `ShutdownMessage` comment and all shutdown-prevention fields, checks, and scope methods. `DispatcherLifetime.cs`, its four WindowsBase tests, and the thirteen presentation window-lifetime cases retain their canonical source hashes. Current dependency-object sealing, dispatcher-object inheritance, named parameter, serialization, and nullable foundation sources were retained. There are no dependency-object field or unrelated product changes.

Before editing, all six-family product-source guards from the already frozen canonical sealing closure passed. Its 18 DLL/PDB/XML files were copied separately and hash-checked. Retained runtime dependencies were hardlinked, and candidate product/actor links were removed individually before copying replacements. Shared hardlinks were never overwritten. The exact baseline and candidate runtime ledgers cover the implementation, facade, other six-family products, test actors, and retained dependencies. All18 candidate product bytes remained identical after the fresh actor builds.

Ignored local artifacts remain under `artifacts/dispatcher-current-integration/{baseline,candidate,frozen-actors}` in this worktree. They contain the exact runtime trees, genuine callers, fresh test actors, raw TRX/TUnit reports, and products. This published directory contains compact text/JSON records, ledgers, selected test outcomes, and hashes; it does not contain runtime trees or binaries. Absolute paths in records identify the actual isolated execution. The older [Dispatcher records](../dispatcher-operations/README.md) describe the original worker and are not current-parent suite results.

## Results

| Gate | Frozen canonical baseline | API A candidate |
| --- | --- | --- |
| Full WindowsBase suite | 169 passed | 196 passed; 27 new |
| Full presentation suite | 1,488 passed | 1,488 passed |
| Wpf.Skia suite | 159 passed | 159 passed |
| Existing WindowsBase lifetime scopes | 4 passed | 4 passed |
| Existing presentation window lifetime | 13 passed | 13 passed |
| Unchanged genuine generic WPF-reference caller | missing generic API | marker31, exit0 |
| Unchanged nullable WPF-reference caller | missing generic API | marker31, exit0 |
| Actual portable SDK source admission | 3 CS0308 errors | 0 warnings/errors; caller marker31 |
| Independent retained-operation/CTS actor | generic API unavailable | both source weak references collected |
| Scoped public/protected WPF declarations | 16 of19 selected members missing/different | all19 match |
| Selected public metadata/NRT custom attributes | generic API unavailable | identical to frozen authoritative nullable A |
| Cached Action queue/pump | 200 B/operation | 208 B/operation |
| Cached `Func<int>` queue/pump | API unavailable | 240 B/operation |

All successful suites have zero failed or skipped tests. Strict WindowsBase, facade, presentation, and fresh actor builds used `-c Release -f net10.0 -m:1 -nr:false -p:UseSharedCompilation=false -warnaserror`, with `DOTNET_GCHeapHardLimit=0x80000000`, `DOTNET_CLI_USE_MSBUILD_SERVER=0`, and `MSBUILDDISABLENODEREUSE=1`. Tests used `--maximum-parallel-tests 2 --report-trx` and absolute results directories. `records/environment.txt` identifies SDK11 RC2 and Linux; the test reports identify the actual .NET10 runtime.

The 27 new cases cover owner and nested waits, real-time finite/infinite/zero/maximum/invalid deadlines, foreign waits, priorities/FIFO, results and null results, shared typed/base task identity, callback/fault identity and routing, self-wait, shutdown, cancellation admission/execution races and token identity, terminal status publication, and callback/CTS retention. Selected current and preserved test outcomes are extracted from the actual TUnit reports in `records/{baseline,candidate}/*-summary.json`.

## Genuine callers, source admission, and metadata

The generic caller is unchanged SHA-256 `0947b20e858ff1f89c16782110af6c557ec28658495d130a05b37a4b9b625897`. The nullable caller is unchanged SHA-256 `92b57715baf57245ba4c5d32e58125eabc9d4670f85c4b0bdad7ea64454f225e`. Both were originally compiled against Microsoft public WPF references, and execute in a private load context against the candidate implementation and actual `WindowsBase` facade. The independent CTS actor remains SHA-256 `48b956c5d6345f8f8c14a0ca52978d71570ff4d0b5708dd6042c2a5ce15e0d9c`.

`validation/DispatcherNullable/Shared/Calls.cs` is compiled unchanged through the current repository's real SDK imports. The recorded selection is `net10.0`, `Portable`, `UseWPF=false`, the .NETCore framework reference, and pinned candidate products. The source-built caller also runs marker31. The frozen nullable observer checks the effective `Unknown` states for new reference positions, including nested generic arguments, typed Result/Task/GetAwaiter, the owner property, and protected slots, while preserving actual null callback results.

The scoped declaration scanner checks exact signature placement, parameter names/default flags, virtual/override slots, generic type shape/nonsealedness, and status literals. Its selected 19 checks all pass. It excludes custom attributes; the separate metadata reader includes public custom attributes and type/method generic-parameter attributes. Removing only file path/SHA fields, the current selected metadata records are byte-identical to authoritative nullable A. Microsoft inputs were public reference metadata only; no implementation bodies were inspected.

## Cost and limits

The same frozen allocation observer warms 20,000 operations and measures 200,000. A costs 208 B per cached Action and240 B per cached generic integer callback. The owner reference adds 8 B to the baseline Action path. The separate B optimization's168/200 B results are not this candidate's costs. Shared-host elapsed ticks are retained as diagnostics and do not establish a speed improvement. Canceled tasks intentionally retain their supplied token; successful/faulted operations release unused source registrations in both directions.

Source, actor, all 18-product, and complete runtime guards pass before/after the applicable runs. The original feature-absence failures remain preserved, including baseline SDK compiler errors and baseline generic loader failures. `records/setup-failures` and `records/execution-notes.txt` also preserve the initial canceled untargeted build and mistaken baseline actor filename; neither is counted as a successful gate.

This is Linux validation. Native Windows/macOS execution, native WPF behavior/timing, and the remaining Dispatcher API surface are unverified. Nongeneric Result/events, mutable priority, additional invocation overloads, frames/hooks, and other missing APIs remain separate work. WebBrowser/Servo source was not developed or modified. No CI jobs were invoked.
