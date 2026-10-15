# DependencyProperty and key nullable boundary receipt

This section starts from a fresh detached worktree followed by a locked fast-forward pull of published `b2232f5f081b2df3b4a9ae9f14135025eb3058b5`. It preserves the published DependencyObject sealed equality repair. The product patch changes exactly 24 declaration islands in DependencyProperty and DependencyPropertyKey. No bodies, initializers, parameter names, runtime guards, overloads, slots, converters or unrelated attributes change.

## Before provenance

The retained published e18 property-change-args closure contains 18 DLL/PDB/XML files. It is a coherent historical before closure for these selected contracts, not a claim that its whole WindowsBase producer equals b223. Its selected DP/key sources and 533 of 534 producer inputs match the pulled parent. The sole expected difference is DependencyObject.cs from the published equality repair. Candidate production builds compile b223's actual sources. The final 534-entry current producer guard matches; 531 historical producer entries outside DO and the two edited files remain identical. Core and System.Xaml reuse guarded, source-matched unchanged products.

The genuine WPF 10.0.13 public reference declarations were inspected with MetadataLoadContext. No Microsoft implementation bodies were inspected. The genuine caller resolves the pinned Windows desktop references; actual SourceSdk resolution records all six candidate managed DLLs. The SDK project imports repository RPF SDK props and targets.

## Results

| Gate | Result |
| --- | --- |
| Genuine caller, nullable/analyzers/warnings-as-errors | 0 warnings/errors, 4.83 s |
| Unchanged actual SDK caller before | 10 errors: 9 CS8604, 1 CS8603, 3.52 s |
| Same physical actual SDK caller after | 0 warnings/errors, 11.31 s |
| Frozen genuine binary on before and after closures | Actual valid registration/key graph passes both |
| Selected public nullable views | DP 76→0; key 4→0 |
| Candidate vs before CLR/non-nullable public shape | No differences |
| RPF source body/initializer entries | 42 unchanged; all eight field declaration token streams unchanged |
| RPF emitted methods/constructors | 45 unchanged, including static initialization |
| RPF fields | All 16 CLR layouts/order/flags/modifiers/non-nullable attributes unchanged |
| Nonpublic declarations | All 15 recursively inspected nullable contracts unchanged |
| Fresh WindowsBase actor, serial | 203/203 passed, 3.951 s |
| Fresh presentation actor, serial | 1,489/1,489 passed, 7.193 s |

The 80 nullable views comprise 74 primary views plus six duplicate public property views. Both sealed class shapes, constructors, primitive positions, already-correct reference positions, parameter names/defaults/modifiers and existing semantic attributes remain controls. The seven existing CompilerGenerated getter marker differences and DP TypeConverterAttribute debt remain separate. This is not a claim of full DP/key or whole-WPF behavioral parity.

Seven field nullable carrier changes are intentional: the public UnsetValue carrier and six compiler-generated reference-property backing fields become Unknown. The latter are DP Name, PropertyType, OwnerType, DefaultMetadata, ValidateValueCallback and key DependencyProperty. Authored private fields, recursive generic Storage nullability, private/internal constructor/helper signatures and nullable warnings remain enabled and unchanged. The UnsetValue initializer runs with annotation analysis restored, preserving its exact initializer tokens and Public/Static/InitOnly flags. Every method body also runs after annotation context restoration.

The same frozen genuine DLL SHA-256 `bbad637d20c0b62e5e93cdb1627787682dacee64908b9dec02b65f5d5ca4b5bb` registers validated writable/read-only properties, reads/writes both, checks type/instance/descriptor metadata identity, adds an unrelated owner, overrides derived metadata through property and key, checks real derived defaults, invokes the real validator and clears a read-only assignment with its real key. Nullable forwarding elsewhere is a compile-only source contract check; invalid null arguments are not executed or newly accepted. Genuine Windows WPF itself was not executed on Linux.

## Build and preservation scope

Normal net10.0 WB, PC, facade and PF gates finish with zero warnings/errors (1.74, 34.26, 6.76 and 38.94 s). Fresh affected WB/PF actors finish with zero warnings/errors (16.79 and 52.11 s). An initial outer multi-target WB invocation selected net8/net9/net11 too, for which intentionally unstaged reference binaries were absent; that target-selection failure is retained. Its net10 WB compile completed successfully, followed by the successful explicit net10 gate. No other target-framework coverage is claimed here.

Product/actor gates use `-f net10.0 -m:1 -nr:false -p:UseSharedCompilation=false -p:BuildProjectReferences=false -warnaserror`, with MSBuild server reuse disabled. Diagnostic tools have their own analyzer policy; genuine and actual SDK callers retain analyzers and nullable analysis without suppression or null-forgiving changes. Source signatures are normalized only as dictionary keys for the body comparison; every actual body/initializer token remains hashed exactly. Symbolic emitted-IL comparison includes local types and exception regions. No performance improvement is claimed for unchanged execution.

Fresh actor source inventories are 28 WindowsBase tracked files (27 C#) and 206 presentation tracked files (202 C#). They are not mixed into a presentation-only count. Runtime tests execute serially. Actor/runtime DLL hashes match the candidate product closure where referenced. Source, template, generated source, SDK/build inputs, caller, genuine binary, products and actor guards pass. These isolated results still require combined-root integration verification before publication.

`records` contains the frozen receipts and manifests; `files.sha256` guards this curated package. Complete ignored evidence, before/after closures and unchanged genuine DLL are under `artifacts/dependency-property-nullable-calls`. Portable caller and C# diagnostic source are under `validation/DependencyPropertyNullableCalls`. No browser, native, signing/Python, root README/worklist or Git commit changes are included.
