# DispatcherOperationCallback validation

This bounded feature adds WPF's intrinsic `System.Windows.Threading.DispatcherOperationCallback` delegate and one `WindowsBase` facade forwarder. It adds no fields, scheduling logic, delegate invocation engine, overloads, or changes to existing execution bodies. Public Microsoft metadata and XML were read; no Microsoft implementation bodies or reference assembly code were executed.

## Frozen source and products

The worker is `/tmp/rpf-dispatcher-operation-callback`. A locked `git pull --ff-only origin main` preceded the initial implementation section, reaching published `d9a8e51d332183b2335572d7bb55e8e271399a53`; its source-matched before closure is `/tmp/rpf-dependency-refresh-authority-root/products`. Initial successful results remain under `runtime002/` and are historical: 319 WindowsBase, 1,528 presentation, and 159 Skia tests (2,006 total).

Before final composition, another locked fast-forward reached published Visual parent **`8fa14263973aead73d0dbd211cb20c4aa8db8cc9`**. The exact published before closure is `/tmp/rpf-visual-ancestry-root/products`. Its 18 products, 540 producer inputs, and 252 existing test inputs were guarded; the sole existing producer difference is the approved facade declaration. The final producer ledger has 541 entries and the test ledger 253, including the new delegate and nine-case test file. Other producers, including the event schema/generator and existing operation/dispatcher execution sources, remain unchanged.

Final coherent 18 products are frozen at `artifacts/dispatcher-operation-callback/composed/products` in that worker; `composed/products.sha256` guards them. Core, System.Xaml, and PresentationCore are retained from the published before closure. WindowsBase implementation, facade, and PresentationFramework were strictly rebuilt against the coherent references, followed by the fresh WindowsBase actor.

| Final product | SHA-256 |
| --- | --- |
| RPF.WindowsBase.dll | `cea4bb942c73462cc944e8a68ed59b4543f2cdc6573c088db4eabf41493be263` |
| WindowsBase.dll | `91a192d538f7e0052564f2f2c94b1210acd727899e65bc4192a983f0e18d4538` |
| PresentationFramework.dll | `4003de6eeaaa034d32970bc172321472d419e347af15f8488cbc3bb3697a6701` |

## Compatibility and execution

`validation/DispatcherOperationCallback/Shared/Caller.cs` was frozen before product edits: SHA-256 **`af372c14deaf0dabe67a376cdf4376c5b913132e5ae21f56b64e7302e3910b6a`**. The original genuine-reference DLL is **`269df853555ae3c295708b461bc440d1d2be0fca254aa4a88868788a0ae69c4a`**. Both are unchanged. The actual RPF SDK project includes that same physical source, with nullable analysis and warnings treated as errors; no caller warning suppression, null-forgiving substitutions, or conditional source differences were added.

| Gate | Before | Final |
| --- | --- | --- |
| Genuine-reference compilation | 0 warnings/errors | Original frozen DLL retained |
| Same-source actual SDK compilation | Five `CS0246` errors, exit 1 | 0 warnings/errors, exit 0 |
| Genuine healthy control | Marker 31, exit 0 | Marker 31, exit 0 |
| Genuine direct callback caller | Missing-type `TypeLoadException`, exit 1 | Marker 31, exit 0 |
| Six genuine and six SDK caller entries | Type absent before | All 12 marker 31, private implementation verified, exit 0 |
| Exact public/protected delegate metadata | Type absent | Raw equality, four method definitions, exit 0 |
| Facade forwarders | 46 authored / 48 emitted exported-type rows | 47 / 49; exactly one canonical addition, no removals |
| Strict WB / facade / PF builds | Guarded published products | All 0 warnings/errors, numeric exits 0 |
| Fresh WindowsBase actor build | Guarded published actor | 0 warnings/errors, exit 0 |
| Managed regressions | Published source epoch | **326 WB + 1,539 PF + 159 Skia = 2,024 passed**, zero failed/skipped |

The delegate is compiler-generated, sealed, and derives from `MulticastDelegate`. Constructor, `Invoke`, `BeginInvoke`, and `EndInvoke` names/types, parameter names, nullable positions, flags/runtime implementation flags, defaults, modifiers, attributes, hierarchy, and interfaces match the pinned WPF 10.0.13 public contract exactly. All reference positions are oblivious (`Unknown`); no raw nullable-attribute normalization was needed. It declares no own fields. The emitted facade comparison resolves nested exported-type scopes and preserves their complete normalized identities; its single addition targets `RPF.WindowsBase`. Genuine private loading independently proves the facade's operational type resolution.

Nine new regressions cover direct/null and multicast behavior, first-error identity, real queued owner-thread/result/task identity, null transport, existing exception routing, physical foreign abort, shutdown, and the generated async delegate methods. Queued callback faults deliberately preserve the existing route: a single task aggregate inner is a `TargetInvocationException`, that exact wrapper is routed, and its base exception is the original callback error. No unwrapping policy was added.

On the tested .NET 10 CoreCLR, generated delegate `BeginInvoke` and `EndInvoke` each throw `PlatformNotSupportedException`. The unchanged genuine caller checks this alongside an ordinary compiler delegate control. **Dispatcher.BeginInvoke remains the operational queue API.** This feature does not implement the CLR's asynchronous delegate runtime and makes no native WPF runtime policy claim.

## Allocation and lifetime

The final cached intrinsic direct-call probe measured **0 bytes per call** over 200,000 iterations after 20,000 warm-ups, preserving identity; its positive `new object()` control measured 24 bytes. Frozen existing actors measured unsubscribed action/typed queue operations at **168/200 bytes**, the stable result getter at **0 bytes**, and an uninitialized operation instance at 80 bytes with the existing eight declared fields. The new delegate has no own fields. These are allocation/layout checks on the available x64 runtime, not a native WPF speed comparison; timing observations are post-only/shared-host and do not establish a speedup.

All four lifetime scenarios passed: completion, fault, explicit abort, and shutdown. They prove strong pending ownership first; after termination the callback/target/argument must collect while the operation/task are retained; then the operation must collect while its task, dispatcher, and real idle owner thread remain alive. The fault scenario also proves the exact task/routed/original exception identities. Physical threads join within bounded waits. Forced managed GC does not certify native cleanup or total-process memory use.

## Reproduction and evidence boundaries

Use the C# projects in [the portable fixture](../../../validation/DispatcherOperationCallback/README.md). From the worker root, with setup loaded:

```sh
dotnet build src/RPF.WindowsBase/RPF.WindowsBase.csproj -c Release -f net10.0 --no-restore -m:1 -nr:false -p:UseSharedCompilation=false -p:BuildProjectReferences=false -warnaserror
dotnet build src/RPF.WindowsBase.Facade/RPF.WindowsBase.Facade.csproj -c Release -f net10.0 --no-restore -m:1 -nr:false -p:UseSharedCompilation=false -p:BuildProjectReferences=false -warnaserror
dotnet build src/RPF.PresentationFramework/RPF.PresentationFramework.csproj -c Release -f net10.0 --no-restore -m:1 -nr:false -p:UseSharedCompilation=false -p:BuildProjectReferences=false -warnaserror
```

These isolated builds seed the published coherent six-family bin/ref closure first; project-reference rebuilding is disabled intentionally. The SDK fixture uses `-p:RpfRuntimeDirectory=<products>` and the current full `/workspace/ReactivePresentationFoundation/src/RPF.Xaml.Compiler/bin/Release/net10.0/RPF.Xaml.Compiler.dll` via `RPFCompilerPath`. The 219-entry reference/input guard pins both public reference directories, XML, and the SDK's metadata loader. Compiler and generated event source inputs are separately guarded.

The metadata CLI is `Metadata.dll <products>` (`net11.0` audit host); `Compare.dll <metadata.jsonl> <before-TypeForwarders.cs> <current-TypeForwarders.cs> <before-WindowsBase.dll> <after-WindowsBase.dll>` requires raw equality plus the exact one-row source/emitted forwarding change. Neither reads Microsoft bodies. Observer invocation is `Observer.dll <caller.dll> DispatcherOperationCallbackFixture.Caller <entry> <output-directory>`. Every successful gate stores and checks its actual numeric exit, rather than trusting a wrapper's final printing command.

Curated evidence includes complete fresh WindowsBase TRX, every suite's raw run summary/exit, raw TRX hashes, exact loaded-product observations, actor/product/source/reference ledgers, metadata, and allocation/lifetime JSON. Presentation and Skia full TRX remain at the guarded worker paths recorded by `raw-trx.sha256`; the retained actors match all 252 published test inputs. They are not newly rebuilt actors for this declaration-only feature. Product binaries and runtimes remain local and immutable pending integration. `source-files.sha256` guards product/test/fixture/guide sources; `files.sha256` guards the curated record.

Preserved failures are historical and excluded from final success counts. Before freezing the final caller, an initial closure counter tripped `CA1508` and an unused-target control failed an overly broad ownership probe; the final frozen caller uses genuine volatile/interlocked observation and an explicit healthy control. Initial actor builds 001/002 failed style checks. A wrapper's final print initially hid actor002's exit 1; that report was explicitly corrected, no actor existed from that failed build, and actor003's real exit 0 was required before execution. The first staging attempt consequently has a preserved missing-actor error. Actor003's first run was **318/319**, because the new probe incorrectly assumed `AggregateException.GetBaseException()` recursively unwraps the contained `TargetInvocationException`. An independent actual-product diagnostic justified inspecting the single inner exception, retaining original identity assertions. Actor004 then passed the initial 319 cases, and the final fresh actor strengthens the wrapper/routed/original checks further. No product behavior was changed for those probes. Tiny final comparison attempts also preserve a wrong net10 CLI path and an initial flat-exported-type assumption; the corrected net11 metadata-only tool handles nested scopes and exits 0.

This certifies the selected managed delegate/forwarder slice, not full Dispatcher parity, Windows/macOS runtime behavior, native rendering, or complete WPF compatibility. CI credits are unavailable; checks ran locally on Linux. Browser/Servo and signing Python were untouched.
