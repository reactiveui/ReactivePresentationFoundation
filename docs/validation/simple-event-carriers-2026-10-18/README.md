# Simple event carrier validation — 18 October 2026

The retained root-run results pass the focused carrier tests, whole-class line coverage, exact public/protected metadata comparison against genuine WPF 10.0.13 REF and runtime owners, and the genuine-REF typed caller against RPF. PresentationCore and ReachFramework each build for net8.0, net9.0, net10.0 and net11.0. The separate official-runtime execution attempt failed during module initialization; it supplies no behavior result. These results establish the managed carrier/delegate scope below. Package publication and SDK profile selection are separate gates.

## Contract and implementation scope

`System.Windows.AutoResizedEventArgs` and `System.Windows.AutoResizedEventHandler` belong to `PresentationCore`. `System.Windows.Xps.Packaging.PackagingProgressEventArgs` and `PackagingProgressEventHandler` belong to `ReachFramework`. Each carrier is a public, unsealed `EventArgs` subclass with one public constructor and getter-only properties. The resize constructor parameter is `Size size`; the packaging parameters are `PackagingAction action, int numberCompleted`. The two delegates return `void` and take `object sender` followed by their exact carrier type as `e`, preserving genuine API reference nullability.

The resize carrier copies its `Size` and returns a value copy without transforming the components. The packaging carrier stores unrestricted enum values and the full signed integer range. Neither class adds input validation. Constructors and getters contain executable code; delegate declarations add no authored method bodies.

## Recorded results

| Gate | Actual result | Retained evidence |
| --- | --- | --- |
| Focused TUnit suite | 3 passed, 0 failed, 0 skipped on Linux net10.0 | test stdout, receipt |
| Whole two carrier classes | 10/10 executable lines, 100%; 0 branches, N/A; >=98% applicable threshold passed | measured scope, raw Cobertura |
| Full declared public/protected metadata | All four selected event types exactly equal to genuine REF and runtime metadata; no attribute/nullability normalization | exits, raw extracts/comparisons, pinned input manifests |
| Compiled delegate bodies | Both event delegates accepted for candidate, REF and runtime: no authored IL bodies | candidate, REF, runtime |
| Genuine-REF typed caller on RPF | Selected callable ABI passed across three physical owners; nine MemberRefs resolved; seven Size cases, 75 packaging cases, 164 callbacks passed | report, observations, bindings, caller metadata |
| ReachFramework Release builds | net8.0/net9.0/net10.0/net11.0 passed, exit 0 | v3475 receipt, stdout |
| PresentationCore Release builds | net8.0/net9.0/net10.0/net11.0 passed, exit 0 on completed retry | v3478 receipt, stdout |
| Official Windows runtime owners on Linux | Failed: PresentationCore module initializer could not load DirectWriteForwarder; selectedCallableAbiPassed=false | raw failure, receipt, stderr |

The initial PresentationCore v3475 build timed out after 180 seconds (exit 137); its receipt and logs are preserved. The successful v3478 retry establishes its build result. The coverage runner's assembly-wide summary includes unrelated code and is not the selected-class denominator: the retained whole-class report identifies every measured carrier line and the raw report hash. Zero branches are N/A, not a claimed 100% branch measurement.

The metadata run also includes the separate provider description/callback pair; only the four event types and two event delegates are in this dossier's acceptance scope. Its delegate body-proof files retain the combined three-delegate run. The same delegate guard passed shared controls: two baselines accepted (exit 0, JSON `accepted=true`) and five mutants rejected (exit 1, JSON `accepted=false`). Actual verification, case outputs, verifier receipt, and producer/verifier source are retained. Those mutations target `ClientSideProviderFactoryCallback`; they support the shared guard and do not claim mutations of either event delegate. Original source-proposal wording predates root's recorded execution.

The caller was compiled against genuine WindowsBase, PresentationCore and ReachFramework 10.0.13 REF bytes, then bound to three physical RPF candidates in an isolated context. `report.json` records `selectedCallableAbiPassed=true`, `resolvedMemberRefs=9`, `sizeCases=7`, `packagingCases=75`, `callbackCalls=164`, and the loaded identities, hashes, MVIDs and paths. The observation result records `passed=true`, `copySnapshotPassed=true` and `independentPayloadsPassed=true`. Null/object senders preserve sender and payload identity. The report explicitly leaves `fullMetadataParityEvaluated=false` and `productBodyProofEvaluated=false`; those are supplied by the independent metadata/body-proof gate above. `nativeDenied=0` records zero denied requests and makes no Windows/native execution claim.

The four product source snapshots, focused test source, source-only independent fixture review, caller/host source and original fixture instructions are retained. Original proposal wording describes the fixture author's execution boundary; actual root-run results are the receipts in this dossier. Evidence paths preserve their original workspace and temporary locations for provenance, not a promise that those absolute paths exist on another machine. No genuine DLL is duplicated in this packet.

No event producer, framework event dispatch, window resize, package creation, printing, rendering, Windows execution or native backend behavior is established. The failed official-runtime attempt is retained as failure; successful Linux RPF calls are direct managed payload/delegate evidence only.

## Source authority and license

Pinned upstream: [dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d](https://github.com/dotnet/wpf/tree/4726a1a94599e1c2aa090f5326e2ca930f016c7d), corresponding to WPF 10.0.13. Guidance/ retains complete upstream carrier/delegate definitions in `AutoResizedEvent.cs` and `XpsInterleavingPolicy.cs`, complete `PresentationCore.ref.cs.txt` and `ReachFramework.ref.cs.txt` API sources, prior discovery excerpts/context, their original hash manifests, and the upstream MIT license. `DpiChangedEventArgs.cs` is context only. The retained original source manifests identify upstream inputs; they are not candidate execution receipts.

The reference hash manifests identify genuine `Microsoft.WindowsDesktop.App.Ref` 10.0.13 inputs. Metadata input manifests separately retain candidate, genuine REF and genuine runtime assembly pins; the typed caller reports its three genuine reference hashes and candidate identities. Preserve these upstream source/reference files, manifests, complete MIT licenses and product copyright notices. The fixture also retains its own MIT license. The [user guide](../../guides/simple-event-carriers.md) describes constructor/getter and delegate use.
