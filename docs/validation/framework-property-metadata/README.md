# Framework metadata inheritance validation

This increment repairs inherited framework metadata, adds the canonical subclassable surface and rejects bindings to non-bindable/read-only targets. It also establishes read-only authority before metadata application. The baseline is published commit `610d2deeddf872a1e49fc9d7791b17f5c1e7bf0c`; final products are the immutable six-family `final-005` set. PresentationFramework SHA256 is `de0a840549478556ff3c108a3c8e87f1c61fd34311d392cabd09131297dfae4f`; WindowsBase engine is `9acacd396127e4b649badde5e7a66bfe82728488f8d0916159b9d97412218445`.

## Managed and declaration gates

Local execution used Debian 13.6, Linux 6.18.44 x64, .NET 10.0.12 and SDK 11.0.100-rc.2.26504.105. Final product and test builds passed with zero warnings/errors and repository analyzers enabled. Fresh unit gates passed without failures or skips:

| Suite | Passed |
| --- | ---: |
| Presentation | 1,430 |
| WindowsBase | 137 |
| SDK | 365 |
| Skia | 159 |
| Compatibility | 10 |
| Total | 2,101 |

Presentation includes thirty new metadata cases. The final focused gate passes 30/30; WindowsBase's six new application/key/failure cases pass 6/6. The original implicit-inheritance test binary also passes its same two formerly failing cases and its full 1,400 tests; these overlapping runs are not added to the total above. All final source, test-actor, product and complete-runtime guards pass. Core and System.Xaml source/output remain unchanged; this record does not claim a fresh Core test run.

Selected public/protected declarations for FrameworkPropertyMetadata, its options and UpdateSourceTrigger match signed Microsoft Windows desktop reference 10.0.13, including all eleven constructors, thirteen properties, protected override slots, parameter names/constants and effective oblivious nullability. These checks use declaration metadata and public documentation; no Microsoft implementation bodies or runtime were inspected.

Two ordinary genuine-reference DLLs execute unchanged on final RPF: eleven metadata entries and two binding entries all return marker 31. Two entries are observation reports, rather than behavioral parity assertions. Before the repair, the original metadata DLL has three successful entries and eight failures; the existing-API blocked-binding case erroneously reads/subscribes its source and applies a value. Afterward, that same blocked case rejects attachment with zero source reads/subscriptions/value changes, while its allowed control still updates 7→9. A separate unchanged WindowsBase-only caller observes read-only status during application, changing its marker 1→31; its host's unrelated PresentationFramework-load condition remains false and is explicitly scoped.

## Rendering, allocation and threading

The shared dashboard's coercion-only DataContext metadata preserves effective inheritance and actual model identity before layout. A real model edit emits one notification on owner thread 1 and changes 934 pixels in each focused frame. Genuine Microsoft WPF Page/BAML and Portable dashboard/probe builds pass. All seven captures are byte-identical to the preceding increment; the added metadata route retains the rendered result. Visual inspection confirms the focused content and catalog; unrelated existing theme gaps remain visible.

Unchanged sample/native binaries serve as regression controls. The Rust/X11 native sample loads and becomes visible, closes once, unloads and reaches Dispatcher.ShutdownFinished on owner thread 1, with zero exit and no deadline expiry. This is Linux host evidence, not native Windows/macOS execution.

The same C# metadata observer passes eight final cases. Four fresh constructor shapes remain at 56 B; warmed flag/default-value operations remain at 0 B. Fresh metadata plus newly supported Merge measures 56 B and has no supported baseline counterpart. Five existing frozen observers pass all 54 allocation/lifetime/threading cases with every measured allocation unchanged. Nine weak-reference lifetime cases, actual callback/exception counts, dedicated-thread rejection and GC positive controls pass. Elapsed ticks during concurrent work establish no CPU ranking or native WPF performance claim.

## Retained corrections and limits

Strict builds retain routine source formatting/type-qualification failures and their corrections; analyzer policies were not relaxed. Two new tests initially used GetValue as a storage warmup. The preserved first actor fails their intended warmed callback-count checks. Replacing only the two setup operations with CoerceValue materializes storage, retaining the exact subsequent callback-count assertions. This does not repair or certify cold first-write coercion timing. The original coercion/reparent binary and four-case inheritance diagnostic remain unchanged controls and pass after the product repair.

Explicit false inheritance overrides remain supported. Constructor option-omission and trigger assignment-tracking details are cleanroom choices inferred from public metadata rules, pending a native WPF comparison. Flag exposure/merging does not implement navigation journals, all inheritance barriers, general dependency-object binding targets or every render-invalidation rule. The existing layout fallback policy is retained. The element inventory remains 53 partial, 132 missing and 0 complete. Generated page name registration before layout is the next compiler gap.

GitHub Actions credits are exhausted. Native Windows/macOS behavior, physical input and full WPF theme/pixel equivalence remain pending; reference compilation is a distinct gate.

## Evidence and reproduction

- [products](products/): strict coherent builds, source reviews, exact pins, new Presentation gates and unchanged failing controls replayed after repair.
- [readonly](readonly/README.md): actual application-time read-only identity, authorization, failure/retry, strict and full WindowsBase gates.
- [genuine](genuine/README.md): reference declarations, public documentation basis, unchanged callers and exact before/after observations.
- [regression](regression/README.md): unchanged SDK, renderer and compatibility actors in separate final closures.
- [allocations](allocations/README.md): all 62 measurements, lifetime/thread controls and complete guarded input inventories.
- [consumers](consumers/README.md): shared source builds, actual dashboard/native receipts, capture comparison and source/runtime guards.

Reusable C# callers and the declaration reader are in [FrameworkMetadataMerge](../../../validation/FrameworkMetadataMerge/README.md); allocation instructions are in [FrameworkMetadata.Measurements](../../../benchmarks/FrameworkMetadata.Measurements/README.md). See the [user guide](../../framework-property-metadata.md) for supported APIs and the [desktop backlog](../../desktop-compatibility-backlog.md) for remaining work. Ledgers preserve original artifact paths as provenance; no implementation/reference binaries are redistributed here. Verify packaged bytes with `sha256sum -c files.sha256` from this folder.
