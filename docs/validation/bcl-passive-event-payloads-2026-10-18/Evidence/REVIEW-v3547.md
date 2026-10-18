# Independent review v3547: single passive BCL payload batch

READY for root integration and managed validation; not built/tested/admitted. Write scope stayed inside this private directory. No managed program, authored script, syntax check, Git, live product or live documentation write was executed.

## Blocking findings and private corrections

1. v3544 declares both WritingCompletedEventArgs and WritingCompletedEventHandler in WritingCompletedEventArgs.cs. Actual root `.editorconfig:1339` sets SST1402 (more than one top-level type) to error. Corrected by splitting the delegate into its own licensed file, preserving namespace/signature/oblivious annotations.
2. v3544 tests rely on existing regular-test project global assertion usings and do not independently verify physical owner/signature/nullability. Added a PresentationFramework-only focused project with central TUnit/coverage references and required assertion usings. Kept every original behavior test unchanged, and added two supplemental tests for owner/API shape, mutable state identity and null delegate arguments.
3. v3543 progress fields carried unrelated SST1456 suppressions. Root `.editorconfig:1391` describes SST1456 as readonly fields storing mutable source-defined structs; int and enum fields do not qualify. Removed these two unnecessary suppressions. Retained readonly fields, canonical private names and assignment order; readonly is an intentional private-only deviation from upstream non-readonly fields. No private metadata parity is claimed.
4. Original Reach metadata tests did not reject unexpected public methods/fields/events or custom attributes on payload type/constructor/property/getter. Strengthened the retained tests accordingly. Emitted metadata remains a root validation requirement.

No public contract or constructor forwarding defect was found in either original proposal. No new enum, writer, manager, PrintTicket or event producer is needed. Whole-name search of live `src` and `schema` returned no six target type names at review time.

## Exact integration map

Copy `product/RPF.ReachFramework/*.cs` (four separate complete files) to `src/RPF.ReachFramework/`.
Copy `product/RPF.PresentationFramework/Documents/Serialization/*.cs` (two separate complete files) to `src/RPF.PresentationFramework/Documents/Serialization/`.
Copy the entire `validation/` tree to `validation/BclPassiveEventPayloadsParityV3547/`.
Do not additionally integrate the unsplit v3544 product file or duplicate the old v3543 validation tree. The consolidated source preserves the complete bodies of all three new payload source files; no source linking or partial-file coverage substitution is used. The three delegate source files remain separate.

Two focused projects:
- `validation/BclPassiveEventPayloadsParityV3547/ReachFocusedTests/ReachFocusedTests.csproj`: one direct ReachFramework project reference, retained five tests (12 completion input combinations, 490 raw progress input combinations, identity/mutation, delegates, exact metadata).
- `validation/BclPassiveEventPayloadsParityV3547/PresentationFocusedTests/PresentationFocusedTests.csproj`: one direct PresentationFramework project reference, retained 10 original cases plus two supplemental tests (12 expected cases).

Both inherit central TUnit 1.75.0 and Microsoft.Testing.Extensions.CodeCoverage 18.12.0; no package version duplication, new external dependency, cross-owner test reference or isolated replacement BCL is introduced. Retained upstream sources are outside both test project folders and must not be compiled.

## Contract review

All six types are public with physical owners as follows:

| Payload and companion delegate | Physical owner | Exact public constructor and base forwarding | New public getters |
| --- | --- | --- | --- |
| System.Windows.Xps.Serialization.XpsSerializationCompletedEventArgs / XpsSerializationCompletedEventHandler | ReachFramework | `(bool canceled, object state, Exception exception)` -> `AsyncCompletedEventArgs(exception, canceled, state)` | none |
| System.Windows.Xps.Serialization.XpsSerializationProgressChangedEventArgs / XpsSerializationProgressChangedEventHandler | ReachFramework | `(XpsWritingProgressChangeLevel writingLevel, int pageNumber, int progressPercentage, object userToken)` -> `ProgressChangedEventArgs(progressPercentage, userToken)` | WritingLevel, PageNumber |
| System.Windows.Documents.Serialization.WritingCompletedEventArgs / WritingCompletedEventHandler | PresentationFramework | `(bool cancelled, object state, Exception exception)` -> `AsyncCompletedEventArgs(exception, cancelled, state)` | none |

Every handler is `void (object sender, CorrespondingPayload e)`. Payload classes remain unsealed. Exactly three public constructors, two new public getters, three delegates; inherited BCL getters remain inherited. Genuine refs/source have no additional public contract attributes and oblivious reference annotations; retained `#nullable disable annotations` matches them. SST2241 constructor and SST1420 getter scoped suppressions preserve explicit canonical metadata. CA1711 preserves canonical delegate names. SuppressMessage is conditional on CODE_ANALYSIS; root must compare emitted attributes, rather than infer binary parity from source.

Canonical Reach enum remains the existing `System.Windows.Xps.Serialization.XpsWritingProgressChangeLevel`; no replacement enum or PF same-name enum is introduced. Progress preserves undefined enum values, signed page/percentage values including int.MinValue/int.MaxValue, percentages below zero/above 100, and exact user-token identity. Completion preserves simultaneous cancellation/error and exact error/state references. The tests intentionally read inherited Error/UserState during cancellation/error: neither payload introduces RaiseExceptionIfNecessary calls.

## Authority and root-only validation still required

Pinned dotnet/wpf source: commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d, WPF 10.0.13. Retained full source, reference C# and MIT licenses are under `validation/Guidance/Reach` and `validation/Guidance/Presentation`.
Source proofs: Reach XpsSerializationManagerAsync.cs:598-697; ReachFramework.ref.cs:939-977; PF SerializerWriterEventHandlers.cs:122-134 and 254-260; PresentationFramework.ref.cs:11244-11248.
Real reference DLL hashes measured read-only:
- ReachFramework.dll: e0778034b9a4f63dd36c01c0be81bd30eed44587094a63798d0283242e46e482
- PresentationFramework.dll: bc08e2cdc2396a5ba481c77184c529c201e6d234de4d7b5773241a61cf1a02a8
Path root: /workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/.

Root must run actual strict analyzers/build/tests, compare the six emitted public surfaces and owners against real reference DLL metadata (including delegate generated members and nullable/custom attributes), and perform genuine-reference-compiled binding replay. Attribute absence assertions cover payloads; a complete ref metadata comparison must account for genuine delegate compiler-generated attributes rather than assert no delegate attributes.

Root must measure >=98% line and branch coverage per complete new executable product file (all three payload source bodies, not a constructor-only fragment). Expected new executable product branches are zero/N/A; verify actual denominators. All three delegates remain subject to existing runtime-generated delegate metadata policy, not fabricated executable source coverage. Expected tests/coverage are not actual results. No native services, event production, Windows behavior or actual document-writing behavior is claimed.
