# DataObjectEventArgs parity V1545

Verification status: **ACCEPTED** for the frozen V1560 candidate closure. The official-reference caller
compiled and executed on .NET **10.0.13**; the focused run passed **5/5**, with zero failures and zero skips.

This fixture targets the complete abstract `System.Windows.DataObjectEventArgs` type in `PresentationCore`.
`GenuineCaller` compiles against physical official WindowsDesktop **10.0.13** `ref/net10.0` assemblies,
provided through `OfficialReferenceDirectory`. It contains no producer project reference.
`CallerHost` and `FocusedTests` load that unchanged official-reference caller against six physical candidate
assemblies from `CandidateDir`: PresentationFramework, PresentationCore, WindowsBase, RPF.WindowsBase,
RPF.Core, and System.Xaml. `ClosureGuard` rejects fallback loads and records their SHA-256 hashes.

The official constructor is internal and the type abstract. A private runtime-generated subtype is allocated
without running its constructor. A visibility-skipping dynamic method invokes the real internal base constructor
on that object, preserving coverage of both valid and rejected event identifiers without a producer API extension.
The fixture covers all three valid event identities with both drag/drop flags, initial inherited state,
null and unrelated event rejection including exception parameter/message, permanent idempotent cancellation,
and inherited RoutedEventHandler multicast dispatch.

The allowed identifiers are the existing `DataObject.CopyingEvent`, `DataObject.PastingEvent`, and
`DataObject.SettingDataEvent` objects. Null and unrelated identifiers must throw `ArgumentOutOfRangeException`
with `ParamName` equal to `routedEvent`, null `ActualValue`, and the standard message from
`new ArgumentOutOfRangeException("routedEvent")`. Successful construction preserves the event identity,
leaves `Source` and `OriginalSource` null and `Handled` false, and exposes the supplied drag/drop flag
through the read-only `IsDragDrop` property.

The read-only `CommandCancelled` property starts false. `CancelCommand()` makes it permanently true,
including after repeated calls or changes to `Handled`, without changing the drag/drop flag or event identity.
`InvokeEventHandler` is inherited from `RoutedEventArgs`; the dispatch check verifies sender/argument identity,
multicast order, and cancellation visibility in a later handler. The fixture's emitted subtype and dynamic
initializer call the real internal constructor and do not add a producer construction API.

`Metadata` uses the shared `FullMetadata` observer from V1340 unchanged. Compare complete official and candidate
raw type observations, including constructors, accessors, attributes, flags, nullability and inherited ownership;
there is no member slice or metadata normalization. `changed-lines.json` includes the complete producer file
with `ranges: null`. The acceptance gate is at least 98% line and branch coverage of that complete file.

Retained full upstream source and MIT license hashes are in `Guidance/SOURCES.md`. Accepted results:

- Complete raw metadata comparison passed (`rawEqual` and `semanticEqual`), rejecting **106** leaf mutations.
- Focused execution passed the closure guard, construction, invalid events, cancellation, and inherited dispatch.
- Whole-file coverage passed: **10/10 executable lines and 6/6 branches (100% each)**, with `ranges: null`.
- The frozen strict fifth build passed with **0 warnings, 0 errors in 85.96 seconds**; the physical closure contains six modules and 1,103 PDB sources.

Receipts are `/tmp/recovery-v1560-results/DataObjectEventArgs-comparison.json`,
`/tmp/recovery-v1560-results/DataObjectEventArgsParityV1545-focused-launcher/receipt.json` and `stdout.log`,
and `/tmp/recovery-v1560-results/DataObjectEventArgsParityV1545-whole-source-coverage.json`.
The [root dossier](../../docs/validation/dataobject-events-2026-10-17/) archive seal is accepted.
The initial nine `DataObject` owner-metadata failures are separate from this accepted base-argument result;
the owner correction belongs to V1587.

Scope is limited to this abstract event-data primitive. The fixture does not establish editor or clipboard
integration, a drag/drop engine, automatic data-object notifications, whole-WPF parity, other target frameworks,
or Windows-runtime replay.

Durable accepted evidence: [sealed archive](../../docs/validation/dataobject-events-2026-10-17/evidence.tar.gz), [SHA-256 manifest](../../docs/validation/dataobject-events-2026-10-17/SHA256SUMS), and [root dossier](../../docs/validation/dataobject-events-2026-10-17/README.md). Receipts listed above are retained inside the archive under `results/initial/`; `/tmp` paths identify their original execution locations. The independent seal verified the outer archive checksum, every inner checksum, actor/runner/tool binary pins, and all nine selected production-source comparisons.
