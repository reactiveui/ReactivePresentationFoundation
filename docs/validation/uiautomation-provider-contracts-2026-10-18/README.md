# UI Automation provider contracts — 2026-10-18

Corrected strict builds passed for `net8.0`, `net9.0`, `net10.0` and `net11.0`, each with zero warnings/errors. The genuine-reference caller resolved all 27 interfaces and 110 declared CLR members against candidate owners without dispatching provider operations. All 27 complete genuine-runtime comparisons passed. **All 27 exact genuine-reference comparisons failed**, and the full metadata process honestly exited 1. Callable ABI success, runtime metadata equality and reference metadata failures remain separate results.

The [guide](../../wpf-uiautomation-provider-contracts.md) describes declarations supplied to application/provider implementations. No automation backend, accessibility tree, event delivery, native COM activation, HWND integration, focus/navigation implementation or Windows provider behavior is supplied or exercised. This private documentation task ran no managed programs, builds, tests, syntax checks or Git operations and changed no live product/document files. Root produced the actual results below.

## Scope and source ownership

| Source batch | Interfaces | Provider | Types | Ordinary methods | Getters | CLR methods |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Core v3310 | 4 | 3 | 1 | 9 | 4 | 13 |
| Actions v3352 | 8 | 8 | 0 | 10 | 17 | 27 |
| Selection/grid/table v3353 | 8 | 8 | 0 | 14 | 13 | 27 |
| Text v3354 | 2 | 1 | 1 | 22 | 2 | 24 |
| Remaining v3355 | 5 | 5 | 0 | 10 | 9 | 19 |
| Total | 27 | 25 | 2 | 65 | 45 | 110 |

Counts exclude inherited duplicates. All use namespace `System.Windows.Automation.Provider`; Types physically owns `IRawElementProviderSimple` and `ITextRangeProvider`, with 22 declared CLR members (20 ordinary methods and two getters); Provider owns the other 25 interfaces and 88 declared members (45 ordinary methods and 43 getters). These owner counts follow selected MethodDefs in the independent body proof. Provider references Types and WindowsBase; Types gains no WindowsBase or Provider edge. `Rect` and `Point` are WindowsBase contracts; `GetBoundingRectangles` returns `double[]`.

The source manifest maps all 27 originals to the five integration batches. Full Types style provenance and Provider style provenance retain source proposals and before/after evidence. Their analyzer-only edits preserve signatures and canonical member order; conditional `SuppressMessage` annotations are absent from emitted metadata, as confirmed by complete runtime equality. Original source-only proposal notes are not build receipts.

## Actual builds and guarded binding

| Gate | Actual result / retained evidence |
| --- | --- |
| Initial strict Types build v3399 | **FAIL**, exit 1, zero warnings, 208 analyzer errors across two sources/four TFMs: receipt, stdout. These are style findings, not product parity results. |
| Corrected strict Types v3411 | **PASS**, four TFMs, zero warnings/errors, receipt elapsed 15.9592434 seconds: receipt, stdout. |
| Corrected strict Provider v3414 | **PASS**, four TFMs and dependency graph, zero warnings/errors, 20.9393991 seconds: receipt, stdout. |
| Genuine REF caller v3406 | **PASS**, compiled against pinned genuine WPF REF owners: receipt. |
| Guarded host v3406 | **PASS**: receipt. |
| Actual guarded binding v3418 | **PASS callable ABI**, exit 0, .NET 10.0.13, ReadyToRun disabled; 27 interfaces, 110 abstract CLR members, 110 resolved member references: receipt, report, member bindings. |
| Host exact raw REF comparison | **FAIL**, all 27 types differ: comparison. Host itself did not evaluate genuine-runtime parity; independent v3415 did. |
| Interface packaging / SDK consumption | No supplied result. Historical enum-only packages, SDK checks and the 27-ID catalog do not prove interface package availability or a complete 27-package feed. |

The host retained genuine-reference identities and emitted callsites, loaded exactly three candidate owners in an isolated context, observed no default-context WPF assemblies, and executed typed null identities/reflection observations only. It dispatched no provider method/getter. `nativeDenied: 0` is not a backend behavior result. Candidate owner hashes are in the report; unchanged caller SHA-256 is `5ca95d41fcf53b38d948fd067396e84f92c559907052c7a19d71e6e1b33ebfc0`.

## Complete metadata, bodies and coverage

Root's final v3417 statistics for the v3415 process record 81 successful complete extractions, 27 genuine-runtime comparison PASS results, 27 genuine-REF comparison FAIL results, and three body-proof PASS results. The overall process receipt records exit 1 in 88.7163196 seconds because the 27 exact REF comparisons failed. All raw extracts, comparisons, stderr and per-command exits are retained under full metadata results.

The genuine REF contracts omit `ComVisibleAttribute`, `GuidAttribute` and `InterfaceTypeAttribute` for all 27 interfaces. Nine also omit `HasFieldMarshal` parameter/return flags: `IRangeValueProvider`, `IRawElementProviderSimple`, `IScrollProvider`, `ISelectionItemProvider`, `ISelectionProvider`, `ITextRangeProvider`, `ITransformProvider`, `IValueProvider` and `IWindowProvider`. Missing REF return-parameter rows additionally yield extracted `HasDefaultValue: true` versus candidate/runtime `false`, while serialized `defaultValue` stays null. There are 36 serialized flag differences and 31 `HasDefaultValue` differences, including repeated property accessors. Those exact differences remain failures; see the independent review and per-interface deltas.

Candidate equals genuine runtime across the complete extracted metadata, including physical owners, identities/full public keys, references, interface/abstract flags, inherited closure, member order/signatures, parameter names/nullability, GUID/COM attributes and all 22 nonempty marshal descriptors. No normalization is applied. Callable ABI admission does not erase reference metadata differences. The 54 reports record 7,850 rejected JSON leaf mutations and 4,202 rejected JSON cardinality mutations from comparator internal loops; these self-checks are separate from external binary controls.

Candidate, genuine REF and genuine-runtime independent body proofs each accepted 27 interfaces and 110 declared methods/accessors: all abstract, RVA zero, no P/Invoke or default bodies. Executable product line and branch denominators are zero and coverage is **N/A**, with no synthetic 100% claim. Raw reports are candidate, REF and runtime.

Root's five physical body-guard mutants all produced JSON `accepted: false` and exit 1: default interface body, nonabstract method with RVA zero, P/Invoke flag, noninterface type flags and private helper body. The byte-identical real-owner baseline and generated abstract-interface baseline both produced `accepted: true`, exit 0. The actual verification, seven-case ledger, all seven result JSON/stderr files, exact manifests and targets are retained without the 77 cloned DLLs. Strict fixture build, producer and verifier passed. Full C# producer source preserves complete owner public keys/module identity. Synthetic controls exercise the body guard only and do not preserve genuine API contracts or establish CLR-loadable provider behavior. Their source README's pending instructions are historical preparation notes superseded by these actual receipts.

Root's eight profile/target negative controls all rejected their invalid inputs with the expected diagnostic: manifest hash, owner file hash, missing owner, duplicate owner, unlisted target, target-list hash, duplicate targets and fake internal owner. The aggregate receipt exits 0; individual raw tool processes exit **134** with unhandled `InvalidDataException`, with core dumps disabled. This is neither a normal exit-1 assertion nor evidence of a product crash defect. The actual results, stdout/stderr and root-run script are retained unchanged.

The candidate metadata map deliberately combines eleven retained physical owners: older accepted PresentationCore, PresentationFramework and Manipulations; fresh UIAutomationTypes, UIAutomationProvider, WindowsBase, Core and Xaml; and three accepted enum owners. This is not a fresh build of all eleven owners. The guarded caller uses three candidate owners. The three metadata manifests, exact target lists, input pins and source manifests are retained under `evidence/full-metadata/`. Root's v3423 postchecks passed for staged files, 27 styled sources and the three manifests; their actual check output is retained with the evidence.

## Preserved earlier evidence

The [twenty-five-enum Types packet](../uiautomation-additional-enums-2026-10-18/README.md), [seventeen-enum packet](../uiautomation-enums-2026-10-18/README.md), [Provider enum packet](../uiautomation-provider-enums-2026-10-18/README.md) and [common admission record](../enum-sdk-admission-2026-10-18/README.md) retain their earlier actual results unchanged. Their enum-only snapshots, binaries, differences, failures and coverage remain historical. The earlier Types zero-method count does not apply to its new 22 CLR interface members. SDK/admission foundation `29d42fc1` registers 27 package IDs; its 18 focused cases, 46 enum bindings and actor coverage do not validate this interface payload.

## Provenance and retained evidence

Authority is dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, supplied as genuine WPF 10.0.13; archive SHA-256 is `468c6d66698d00c1e7fbb42c777cfb3c2f6d9af59c4742a4c6fe6ea4d151ecac`. The five batch directories in `provenance/` retain all full originals, both complete owner reference sources, original hash manifests, source review and unchanged MIT licenses. The full upstream MIT license remains at packet root. Original source paths begin `src/Microsoft.DotNet.Wpf/src/UIAutomation/<Owner>/System/Windows/Automation/Provider/`; reference sources use `<Owner>/ref/<Owner>.cs`.

Styled proposals and exact compiled source hashes accompany untouched originals. Raw receipts/manifests preserve original absolute paths as historical evidence. Genuine DLL corpora are not duplicated: pinned genuine hashes, identities, package provenance and licenses identify the existing genuine evidence. Compatible identities and public signing do not establish Microsoft authorship of RPF files or a Microsoft signature. No verification seal is authored by this documentation task.
