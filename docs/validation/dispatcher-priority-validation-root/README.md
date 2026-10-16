# ValidatePriority current integration

Parent `d9a8e51d332183b2335572d7bb55e8e271399a53` includes the P2 property
publication correction, Dispatcher events, Result and prior declaration repairs.
This composition adds the canonical static validator without changing existing
dispatcher producers, timer checks or property-system code.

The same physical WPF caller produces three CS0117 errors through the actual SDK
against the published P2 closure, then builds with zero warnings/errors. All
valid levels Inactive through Send are accepted; other values produce the
documented InvalidEnumArgumentException and supplied parameter name. Valid calls
are thread independent and create no dispatcher association.

WindowsBase, the facade and PresentationFramework build normally with zero
warnings/errors. Core, System.Xaml and PresentationCore remain guarded controls;
the coherent eighteen DLL/PDB/XML products are frozen. Current regressions pass:

| Linux actor | Passed | Failed / skipped |
| --- | ---: | ---: |
| Fresh WindowsBase | 317 | 0 / 0 |
| Presentation | 1,528 | 0 / 0 |
| Skia | 159 | 0 / 0 |
| **Total** | **2,004** | **0 / 0** |

The seven new WB cases extend boundaries, diagnostic names, actual foreign
threads and queue/reentrant controls. PF/Skia retain the preceding source-matched
P2 actors; no assertion changes are made to existing tests. All processes exit
zero with maximum parallelism two. The 539 selected producer inputs, 251 combined
test-source files, fourteen fixture files and staged runtimes pass post-run
guards. Actor/product identities, raw TRX counters/report hashes and guard-ledger
hashes accompany this record; complete runtimes/reports remain local.

The [independent current gate](../dispatcher-priority-validation-root-independent/README.md)
replays the unchanged genuine binary and fresh actual SDK caller against the
actual closures. Pure WB validation requires a private WB owner, rather than an
unused PF load; separate healthy controls prove private PF loading. Selected
canonical flags, names, types, defaults, noncompiler attributes and recursive
effective nullability match. The single NullableContext(0) compiler carrier
differs from WPF's encoding and is explicitly retained; raw attribute identity
is not claimed. All other pre-existing selected contracts and seventeen emitted
Dispatcher fields remain unchanged.

Source comparison finds thirty-nine existing bodies/initializers unchanged,
twelve authored fields unchanged, and one intended new method. The generic
unchanged-file check's exit one is expected for this addition, not an IL proof.
Warmed valid calls allocate zero bytes with a 24 B positive control. Existing
operation controls remain 168/200 B, raw 80 B with eight fields, and cached Result
access remains zero bytes with stable identity. No before-method timing is
invented for a missing API, nor any native WPF performance comparison claimed.

The [isolated report](../dispatcher-priority-validation/REPORT.md) preserves its
earlier DTO and Events epochs; [peer review](../dispatcher-priority-validation-independent/README.md)
accepts that frozen delivery. Those older counts are separate from the P2
composition above. See the [user guide](../../dispatcher-priority-validation.md)
and [C# fixtures](../../../validation/DispatcherPriorityValidation/README.md).
Native Windows/macOS checks, mutable priority and complete Dispatcher parity
remain pending. Browser, native and signing code are unchanged. `run.sh.txt`
records commands; `files.sha256` covers payloads except itself.
