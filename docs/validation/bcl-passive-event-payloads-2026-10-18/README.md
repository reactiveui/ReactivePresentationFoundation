# BCL completion and progress payload validation — 18 October 2026

The recorded root-run focused tests, whole-file coverage, exact metadata, genuine-REF typed callers, four-target owner builds and negative controls pass for these six passive contracts. Root approved admission within this managed scope after the final root JSON and hash checks of this documentation packet passed. Package publication and SDK profile selection are separate gates. The earlier [resize and packaging dossier](../simple-event-carriers-2026-10-18/README.md) concerns different payloads.

## Contract and scope

The selected surface is six types: `System.Windows.Xps.Serialization.XpsSerializationCompletedEventArgs`, `XpsSerializationCompletedEventHandler`, `XpsSerializationProgressChangedEventArgs` and `XpsSerializationProgressChangedEventHandler` in physical `ReachFramework`, plus `System.Windows.Documents.Serialization.WritingCompletedEventArgs` and `WritingCompletedEventHandler` in physical `PresentationFramework`.

The three payloads are public, unsealed classes with public constructors. The completion constructors are `(bool canceled, object state, Exception exception)` for XPS and `(bool cancelled, object state, Exception exception)` for writing; both inherit `AsyncCompletedEventArgs` and forward to `base(exception, cancellationFlag, state)`. The XPS progress constructor is `(XpsWritingProgressChangeLevel writingLevel, int pageNumber, int progressPercentage, object userToken)` and forwards percentage and token to `ProgressChangedEventArgs`; its own getter-only properties expose `WritingLevel` and `PageNumber`. The delegates return `void` and take `object sender` and their exact payload type as `e`. Reference parameter nullability is oblivious, matching the pinned WPF API.

Completion `Cancelled`, `Error` and `UserState` are inherited BCL properties: cancellation and error may coexist, property reads remain available, and error/state identity is preserved. The progress payload stores page/level directly and inherits unvalidated percentage/token storage from the BCL. Undefined enum values and all signed integer values are preserved. State objects are retained references. The [user guide](../../guides/simple-event-carriers.md#completion-and-xps-progress-payloads) gives constructors, properties and caller-invoked callback examples.

## Recorded results

| Gate | Actual result | Required retained evidence |
| --- | --- | --- |
| Reach focused tests | 5 passed, 0 failed, 0 skipped on Linux net10.0 | v3571 raw output, receipt |
| Presentation focused tests | 12 passed, 0 failed, 0 skipped on Linux net10.0 | v3580 raw output, receipt |
| Whole two Reach payload files | 8/8 executable lines, 100%; 0 branches, N/A; >=98% applicable threshold passed | root measured scope, raw Cobertura |
| Whole WritingCompletedEventArgs file | 2/2 executable lines, 100%; 0 branches, N/A; >=98% applicable threshold passed | root measured scope, raw Cobertura |
| Exact public/protected metadata | All six selected types exactly equal genuine WPF 10.0.13 REF and runtime metadata; 18 extracts and 12 comparisons passed without normalization | process exits, raw extracts/comparisons, pinned inputs, v3581 receipt |
| Compiled delegate bodies | All three selected delegates passed for candidate, REF and runtime; no authored IL method bodies | candidate proof, REF proof, runtime proof |
| Genuine-REF typed caller on RPF | Passed: 11 selected MemberRefs/callsites, 5 inherited BCL MemberRefs/callsites, 22 cases, 129 callbacks, two physical owners and zero support assemblies | report, bindings, BCL bindings, observations, v3584 receipt |
| Initial strict net10.0 owner builds | Reach v3570 and Presentation v3576 passed | Reach receipt, Presentation receipt |
| ReachFramework and PresentationFramework four-target builds | Both owners passed net8.0, net9.0, net10.0 and net11.0; all exits 0 | v3585 net8/net9/net11 receipts and logs; net10 strict receipts above |
| Same genuine-REF caller on official WPF runtime owners | Passed the same 22 managed cases and 129 callbacks on Linux with ReadyToRun disabled; no Windows behavior claim | official report, observations, stdout, v3584 receipt |
| Negative guards | All 14 controls rejected as intended with exit 2: nine input controls and five global managed-load controls | input outcomes, load outcomes, raw results/manifests, v3592 receipt, fixture-build receipt |

Constructors contain executable code even though the completion classes declare no properties. Their class/file coverage cannot be marked N/A. Progress constructors and getters are included in the complete file measurement. The runner's assembly-wide coverage summary includes unrelated code and does not define the selected-file denominator; the measured scope reports enumerate all selected executable lines with source/raw-report hashes and no range restriction. Delegate declarations contain no authored method bodies; apply the independent delegate metadata/body policy. A measured zero branch denominator is N/A, not 100%. Expected coverage and source-level test descriptions are not execution results.

The six v3585 owner builds for net8.0/net9.0/net11.0 use `--no-restore --no-dependencies` against the existing real primed dependency graph and compile the real new owner source. They are not fresh whole-graph builds. Net10.0 is supplied by the separate strict v3570 Reach and v3576 Presentation builds.

Evidence binds the reviewed source, candidate assembly bytes and exact genuine inputs through the retained hashes and reports. A typed caller demonstrates only selected callable ABI behavior; it cannot establish full metadata parity or product body proof by itself. Linux RPF execution establishes managed payload/delegate behavior only. An official-runtime failure remains a failure and supplies no Windows behavior result.

The 33-operation metadata run contains 18 extracts, 12 exact comparisons and three delegate-body proofs, each selecting all three delegates. There is no attribute or nullability normalization. Candidate/source, genuine REF/runtime and tool hashes plus input postchecks are retained alongside the raw results. The typed caller independently reports `fullMetadataParityEvaluated=false` and `productBodyProofEvaluated=false`; it does not replace this metadata gate.

The successful RPF and official runs use the same genuine-REF-compiled caller, with 12 completion-matrix cases, seven raw-progress cases, two null-argument cases and one multicast short-circuit case (22 cases total). Each reports 129 synchronous callbacks, exactly two physical candidate owners, `actualSupportCount=0` and `selectedCallableAbiPassed=true`. The source, assembly identities, hashes, MVIDs, selected MemberRefs/callsites and inherited BCL bindings are retained in each report. The final caller/host/preparer source includes root's genuine WindowsBase REF pin and removal of the conflicting core WindowsBase facade; earlier author instructions are retained as source provenance.

The first v3582 replay failed because the root environment did not set literal `COMPlus_ReadyToRun=0`; its stderr and receipt are preserved. The successful v3584 replay set both `DOTNET_ReadyToRun=0` and `COMPlus_ReadyToRun=0`. The official result demonstrates these selected managed payloads and direct synchronous delegates on the Linux host; it does not demonstrate Windows execution or an event-producing backend. Zero observed `GuardedContext.LoadUnmanagedDll` requests is limited to that hook. The report explicitly leaves process-wide native observation and product native source/PE guards unevaluated; those require separate root evidence.

The nine negative input controls cover manifest hash, file hash, MVID, identity, extra file, extra directory, wrong selected member, wrong inherited BCL member and unused support. All reject with the intended diagnostic and exit 2. The five managed-load controls reject unknown Default-context loads, `Assembly.LoadFile`, another ALC, direct non-snapshot guarded stream loads and a Default-context WPF load. Their actual diagnostics identify the global managed-load audit. These controls validate rejection behavior, not malicious product behavior or process-wide native monitoring. Missing-support is N/A because this selected fixture demands zero support assemblies; no fictitious missing-support case is counted. Control fixture source and raw outcomes are retained without binaries.

No writer, serialization manager, PrintTicket pipeline, event producer, framework event dispatch, printing, package creation, rendering or native backend implementation or behavior is established. Complete upstream files below include broader source context solely as authority.

## Pinned source authority and license

Upstream is [dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d](https://github.com/dotnet/wpf/tree/4726a1a94599e1c2aa090f5326e2ca930f016c7d), used with genuine `Microsoft.WindowsDesktop.App.Ref` 10.0.13. The retained Guidance contains full upstream source/reference text and full MIT licenses. No genuine DLL is copied.

| Retained authority | Original path beneath `src/Microsoft.DotNet.Wpf/src/` at the pinned commit |
| --- | --- |
| `Guidance/Reach/XpsSerializationManagerAsync.cs` | `ReachFramework/Serialization/manager/XpsSerializationManagerAsync.cs`; selected payload/delegate declarations near lines 598–704 |
| `Guidance/Reach/ReachFramework.ref.cs.txt` | `ReachFramework/ref/ReachFramework.cs`; selected public surface near lines 939–977 |
| `Guidance/Presentation/SerializerWriterEventHandlers.cs` and identical Reach context copy | `PresentationFramework/System/Windows/Documents/Serialization/SerializerWriterEventHandlers.cs`; selected class near lines 122–134 and delegate near 254–260 |
| `Guidance/Presentation/PresentationFramework.ref.cs` | `PresentationFramework/ref/PresentationFramework.cs`; selected class/delegate near lines 11244–11248 |
| `Guidance/Reach/PresentationFramework.ref.ownership-excerpt.txt` | Ownership context excerpt from the same PresentationFramework reference source; the complete source is retained above |
| `Guidance/Reach/DOTNET-WPF-LICENSE.txt`, `Guidance/Presentation/LICENSE.TXT` | Upstream complete MIT `LICENSE.TXT` |

Guidance/SHA256SUMS.txt pins every retained guidance file, including the original Reach source hash manifest and genuine reference assembly hash manifest. The latter identifies genuine `ReachFramework.dll` and `PresentationFramework.dll` under `Microsoft.WindowsDesktop.App.Ref/10.0.13/ref/net10.0`. Source and reference pins identify authority, not runtime acceptance. Preserve upstream MIT notices and the product's project and upstream copyright/license headers.

The six reviewed product-source snapshots, their packet-relative hashes, original v3547 source manifest, focused test source and source-only independent review v3547 are retained. The WritingCompletedEventArgs snapshot includes root's subsequent style correction: importing System.ComponentModel and shortening the base-class spelling; its current hash is in the packet-relative manifest and measured coverage. The original manifest remains historical provenance. The review's expected tests and coverage describe intended checks, not actual results. Absolute paths in evidence retain execution provenance and are not portability promises. No agent-authored execution or seal is represented here; root performs the final packet checks.
