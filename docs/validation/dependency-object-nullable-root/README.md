# Dependency-property call annotations: current integration

Parent `e0397636f1ecd22e484179ab8d319c31369ca318` includes canonical property
callbacks and the Dispatcher allocation optimization. Six product files receive
16 narrow declaration-annotation islands; no method body is edited. They cover
DependencyObject calls and their existing Freezable, FrameworkElement,
FrameworkContentElement and TextElement overrides. Names, CLR signatures,
runtime validation and existing virtual slots are retained.

WindowsBase, PresentationCore, its WindowsBase facade and PresentationFramework
build normally with zero warnings/errors. Core and System.Xaml are retained
unchanged. The same physical nullable-enabled caller builds through the actual
RPF SDK with zero warnings/errors and its original warning settings. This
includes ordinary `(int)GetValue(...)` property wrappers, object returns and
nullable forwarding through property/key overloads. Null identifiers remain
invalid at runtime; compiling as WPF does is not permission to use invalid values.

| Current product | SHA-256 |
| --- | --- |
| RPF.WindowsBase.dll | `778a45b549a47dfca7e9f60a5e97b042479038f16ae57d17e6137af5bf8a96ab` |
| WindowsBase.dll facade | `02d9f5640dcc053deb8aaf3f1e7f5f077d1f8898f8924c2484aff1f86e68c8f6` |
| PresentationCore.dll | `783a988fd2686bf6cbb9c930c7adad69bda30a83f18cdd9c7d530cd2ef6445d4` |
| PresentationFramework.dll | `3f7c00abbe0ce23322698573970635daea9f51687aed8066c8726fe4478271ef` |

The [independent current comparison](../dependency-object-nullable-root-independent/README.md)
checks the genuine WPF caller and fresh SDK binary against the current private
closure, public nullable/slot/attribute projections and actual emitted RPF
instructions. It uses the published callback products as the true before epoch.
The [historical worker record](../dependency-object-nullable-calls/README.md)
retains its distinct25-error source baseline and selected historical-product
provenance; its before and after closures are not relabeled as these current
main products.

| Retained unchanged Linux actor | Passed | Failed / skipped |
| --- | ---: | ---: |
| WindowsBase | 203 | 0 / 0 |
| Presentation, rebuilt after Application revision849 | 1,488 | 0 / 0 |
| Skia | 159 | 0 / 0 |
| **Total** | **1,850** | **0 / 0** |

All three processes exit0 with maximum parallelism2. These are the current
callback integration's exact actor bytes, replayed over the fresh annotation
products. No enum, binary method signature, test, assertion or behavior changes
require a new actor. The isolated worker separately built fresh actors and
passed203/1488 serially; those runs are not added to this1850 total.

All18 DLL/PDB/XML files,534 selected managed/schema/template producer inputs and
complete runtime ledgers retain their hashes after execution. Logs, numeric
exits, exact actors, raw TRX hashes/counters and guard-ledger hashes accompany
this record. Immutable dependencies are hardlinked only within the workspace
filesystem; new candidate products are copied separately. Full reports/runtime
trees remain ignored local evidence. `run.sh.txt` records the actual commands;
`files.sha256` covers payloads except itself.

No microbenchmark or CPU improvement is claimed for annotation-only changes.
Broader nullable contracts, missing dependency-object APIs and canonical
nonvirtual restrictions remain separate work. This does not certify full WPF
parity or native Windows/macOS operation. Browser, native/Rust, signing and
coauthor application/release/IDE sources are unchanged.
