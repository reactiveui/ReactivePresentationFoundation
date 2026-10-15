# Dispatcher Result: current integration

Parent `e8c951e6ee7d0ccba2c535eed084dbfb2d8342df` contains source-preserving current
values, canonical property annotations and identity overrides. This adds the
canonical nonvirtual object-returning `DispatcherOperation.Result` and preserves
actual legacy delegate results. Typed Result continues to wait and propagate its
task outcome. The existing callback slot becomes completed-result storage; no
operation fields are added. The [user guide](../../dispatcher-operation-result.md)
explains ownership, terminal policies and the custom RPF TimeProvider admission
difference. Native ambiguous policies remain unverified.

| Current product | SHA-256 |
| --- | --- |
| RPF.WindowsBase.dll | `e7ef5ae7760ffd4479be3ff339bf403748f72762e34328d52e50cbf2a81dbea9` |
| WindowsBase.dll facade | `5946b9ce39b047c49e4a44f39d8800b9a509509a80cee22563aba83bb13bd6be` |
| PresentationFramework.dll | `3012d68ac2485db440b70de943cb5e9a7132088b8694da5661b9efd3b0a10c32` |

WindowsBase, its facade, PresentationFramework and the fresh WindowsBase actor
build normally with zero warnings/errors. Core, System.Xaml and PresentationCore
remain unchanged. Presentation and Skia actors are retained from the preceding
source-compatible current-value integration; presentation test sources are
unchanged. Actor hashes and complete staged runtime guards bind these epochs.

| Linux actor | Passed | Failed / skipped |
| --- | ---: | ---: |
| Fresh WindowsBase | 258 | 0 / 0 |
| Retained current presentation | 1,512 | 0 / 0 |
| Retained Skia | 159 | 0 / 0 |
| **Total** | **1,929** | **0 / 0** |

All three processes exit 0 with maximum parallelism 2. Eighteen new focused cases
exercise pending/executing/completed reads, returned delegate payloads, owner and
foreign-thread snapshots, exception/cancellation behavior, legacy argument and
exception identity, release and concurrent result publication. Existing current
value and cancellation-lifetime tests remain intact.

The same physical actual-SDK source has exactly two CS1061 errors against the
preceding products and compiles with zero warnings/errors against this closure.
Both ProductDirectory (the fixture's explicit references) and RpfRuntimeDirectory
(SDK selection) bind the chosen products; the compiler path is the current full
DLL. The first local command omitted ProductDirectory and failed with four
unrelated resolution errors; its log/exit are preserved as an invalid invocation,
separately from the corrected missing-API baseline. No fixture or product source
was changed to hide it. `source-sdk-selection.txt` records resolved references.

The [independent current gate](../dispatcher-result-root-independent/REPORT.md)
replays unchanged genuine/SDK callers, scoped canonical metadata, allocation and
retention controls. The [isolated report](../dispatcher-operation-result/REPORT.md)
and [source review](../dispatcher-operation-result-independent/README.md) retain
their original test counts and epochs. Action/typed/legacy queue-and-pump costs
remain 168/200/264 B, and warmed Result reads allocate 0 B in bounded Linux tests;
intentional result ownership may retain objects despite equal allocation counts.

All 18 DLL/PDB/XML products, 536 selected producer/schema/template inputs, 241
combined test-source files, caller source and staged runtime bytes pass their
post-run guards. Logs/exits, actor/product/source hashes and raw TRX hashes/counters
are retained here; full runtime ledgers and reports remain local. Linux runtimes
include required assets, omit unused native RIDs and copy mutable products/actors
separately from immutable dependency hardlinks. `run.sh.txt` records commands;
`files.sha256` covers payloads except itself. Windows/macOS native execution,
operation events/priority and broader Dispatcher parity remain separate work.
Browser, native and signing sources are unchanged.
