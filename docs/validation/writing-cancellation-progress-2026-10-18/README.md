# Writing cancellation and progress payload validation — 18 October 2026

Root approved admission of these four writing contracts within the recorded managed test and metadata scope after final root packet checks passed. Strict owner/focused builds, four focused tests, whole-file coverage, exact metadata and all four owner framework targets pass below. Genuine-REF typed runtime replay has not run for these four writing contracts; no Windows behavior is established. The [earlier BCL payload dossier](../bcl-passive-event-payloads-2026-10-18/README.md) covers different contracts. Package publication and SDK profile selection remain separate root gates.

## Contract and scope

The four selected public types are `System.Windows.Documents.Serialization.WritingCancelledEventArgs`, `WritingCancelledEventHandler`, `WritingProgressChangedEventArgs` and `WritingProgressChangedEventHandler`, all in physical `PresentationFramework`. The two classes are unsealed. The [guide section](../../guides/simple-event-carriers.md#writing-cancellation-and-progress-payloads) provides the exact constructors, delegates and a caller-invoked example.

`WritingCancelledEventArgs(Exception exception)` derives directly from `EventArgs`, stores the exception unchanged, and exposes getter-only `Exception Error`. Null and exception identity are preserved. Reading `Error` returns the exception; it does not throw it. There is no inherited completion cancellation or user-state contract on this class.

`WritingProgressChangedEventArgs(WritingProgressChangeLevel writingLevel, int number, int progressPercentage, object state)` derives from the real BCL `System.ComponentModel.ProgressChangedEventArgs` and calls `base(progressPercentage, state)`. Its own getter-only `WritingLevel` and `Number` return the supplied enum and sequence number. Inherited `ProgressPercentage` and `UserState` expose unchanged percentage and state. Undefined enum values, negative numbers, percentages outside 0–100 and the full signed integer range are not rejected or clamped. State is the original reference, including null; mutations of a referenced object remain visible. This writing payload uses `Number`; the separate XPS progress payload uses `PageNumber`.

Both delegates return `void` and take `object sender` followed by their exact payload type as `e`. Public reference nullability is oblivious, matching genuine WPF. The reviewed source uses private readonly storage; no public behavior change is intended. The complete emitted public/protected metadata, attributes, nullability, constructor names/order and generated delegate members match genuine reference and runtime metadata without normalization, as recorded below.

## Verification status

| Root gate | Actual result | Retained evidence |
| --- | --- | --- |
| Strict real PresentationFramework net10.0 analyzer build | PASS, exit 0 | [v3603 receipt and logs](Evidence/builds/return-writing-owner-build-v3603/) |
| Strict focused project analyzer build | PASS, exit 0 | [v3623 receipt and logs](Evidence/builds/focused-build-v3623/) |
| Focused tests | 4 passed, 0 failed, 0 skipped, Linux net10.0; includes 840-row matrix | [v3625 raw output and receipt](Evidence/coverage/tests-v3625/) |
| Whole two payload files line coverage | 10/10 executable lines, 100%; >=98% applicable threshold passed | [root measurement](Evidence/coverage/writing-coverage.json), [whole-file scope](Evidence/coverage/writing-scope.json), [raw Cobertura](Evidence/coverage/tests-v3625/results/coverage.cobertura.xml) |
| Whole payload file branch coverage | 0/0 measured branches, N/A | Same complete-file measurement; zero denominator is not 100% |
| Exact public/protected metadata | Four writing types exactly equal genuine WPF 10.0.13 REF and runtime; 12 extracts and 8 exact comparisons passed | [raw selected results](Evidence/metadata/results/), [pinned inputs](Evidence/metadata/inputs-v3618/), [root receipt](Evidence/metadata/actual-v3618/receipt.json) |
| Compiled delegate body policy | Both writing delegates passed for candidate, REF and runtime | [candidate proof](Evidence/metadata/results/candidate-delegate-body-proof.json), [REF proof](Evidence/metadata/results/reference-delegate-body-proof.json), [runtime proof](Evidence/metadata/results/runtime-delegate-body-proof.json) |
| Owner builds across net8.0/net9.0/net10.0/net11.0 | PASS, all exits 0; net8 36.8s, net9 40.0s, net11 41.1s; strict net10 above | [v3626 receipts and logs](Evidence/builds/four-targets-v3626/) |
| Genuine-REF typed caller and genuine managed runtime replay for these four writing types | NOT RUN; no result claimed | Earlier BCL payload replay covers different contracts |
| New writing negative/load controls | NOT RUN; no new control result claimed | Admission scope is the recorded managed tests/builds and metadata |
| Admission and final packet checks | Root approved managed-scope admission; final packet checks passed | Final bytes, hashes and metadata JSON checked before integration |

The retained final focused test source has four tests, including a 6 × 5 × 7 × 4 = 840-row progress matrix, null/error identity, mutable state identity, delegate transport and canonical metadata assertions. All four passed in root run v3625. Constructors and getters are included in complete-file coverage: WritingCancelledEventArgs contributes 4/4 lines and WritingProgressChangedEventArgs 6/6; neither class is N/A. Delegate declarations have no authored method bodies; their generated metadata/body proofs are independent of coverage.

No writer, event producer, framework event dispatch, serializer, PrintTicket pipeline, printing, package creation, rendering or native backend behavior is established. Source authority, portable source reasoning and Linux replay cannot establish genuine Windows behavior. Any managed-load observation or native-monitoring claim requires its own root evidence with an explicit observation boundary.

## Pinned source authority and license

Authority is genuine WPF 10.0.13 at [dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d](https://github.com/dotnet/wpf/tree/4726a1a94599e1c2aa090f5326e2ca930f016c7d). Complete upstream files and the complete MIT license are retained in [Guidance](Guidance/):

| Retained file | Original path under `src/Microsoft.DotNet.Wpf/src/` |
| --- | --- |
| `SerializerWriterEventHandlers.cs` | `PresentationFramework/System/Windows/Documents/Serialization/SerializerWriterEventHandlers.cs`; progress class near lines 139–184, cancellation class near 190–214, delegates near 246–250 and 268–272 |
| `PresentationFramework.ref.cs.txt` | `PresentationFramework/ref/PresentationFramework.cs`; selected declarations near 11238–11243 and 11257–11263 |
| `SerializerWriter.cs` | `PresentationFramework/System/Windows/Documents/Serialization/SerializerWriter.cs`; full upstream context only, not an implemented writer dependency |
| `LICENSE.TXT` | Complete upstream MIT `LICENSE.TXT` |

[Guidance/SHA256SUMS.txt](Guidance/SHA256SUMS.txt) pins retained authority bytes. [Reference assembly hash provenance](Guidance/reference-assembly-SHA256SUMS.txt) records genuine `Microsoft.WindowsDesktop.App.Ref/10.0.13/ref/net10.0/PresentationFramework.dll`; no DLL is copied. Authority pins do not establish runtime acceptance. Preserve both upstream notices and the product's project/upstream license headers.

The final independent review v3587 is retained as [Evidence/REVIEW-v3587.md](Evidence/REVIEW-v3587.md), together with all four complete [product snapshots](Evidence/product-source/), their [packet-relative hashes](Evidence/product-source-SHA256SUMS.txt), the project MIT license, and the complete [focused test project](Evidence/focused-tests/). The original v3579 manifest is historical provenance and is not a hash manifest for the later reviewed product bytes. The source-only review's expected checks are not execution receipts. All documentation-agent writes remain private; no managed program, build, test, authored script, syntax check, Git operation or live source/document write was executed by this agent.

The shared root metadata v3618 run passed 33 operations for six types: these four writing types plus two Return contracts. The packet retains the four writing type result directories (12 extracts and 8 comparisons), the complete process-exit record and three shared delegate proofs. Each proof selects three delegates: two writing delegates and one Return delegate. The unrelated Return type extract directories are not duplicated here. Complete input manifests retain shared-run provenance; metadata equality does not demonstrate runtime behavior. No attribute or nullability normalization is claimed.

The strict owner v3603 build uses `--no-restore --no-dependencies` against the real existing dependency closure. It compiles the actual owner source with analyzers and warnings as errors; it is not a fresh whole-graph build. The product bytes remain identical to independent review v3587. The final focused project was renamed `WritingFocusedTests.csproj`; its retained source includes later root style corrections and the `CheckGetters` helper extraction required by SST1442. The original v3587 review is historical source provenance, not a claim that its older test bytes were executed. Root receipts, source pins and final measurement identify the executed inputs.

The v3626 net8.0, net9.0 and net11.0 owner builds likewise use `--no-restore --no-dependencies` against the existing real dependency closure; all three exits are zero. Together with strict net10.0 v3603, they cover all four owner target frameworks. They do not establish fresh dependency-graph builds, package publication or SDK profile selection. Root plans atomic integration with the two separately documented Return contracts; their evidence does not enlarge this writing dossier's four-type acceptance scope.
