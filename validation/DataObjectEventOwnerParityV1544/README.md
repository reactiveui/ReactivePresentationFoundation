# DataObject attached event owner fixture

Verification status: **raw nine-member metadata, final focused verification,
whole-source coverage and genuine-reference caller PASS; archive seal ACCEPTED**. The final actor passed identity and source checks
for six modules and 1,103 PDB source documents. The strict sixth build completed
with zero warnings and zero errors in 73.94 seconds
(`/tmp/recovery-v1560-results/framework-sixth.log`).

Scope is exactly nine declared DataObject members: CopyingEvent, PastingEvent, SettingDataEvent, and the matching six public static typed Add/Remove helpers.
Existing data formats, clipboard behavior, constructors, and the full DataObject API are outside acceptance.
The existing `src/RPF.PresentationFramework/DataObject.cs` edits add `partial`
and a blank line; its original nullable reference annotations are restored.
The new event file uses `#nullable enable annotations`. The official reference
declares `NullableContext(1)` and `NullableAttribute(0)` on the `DataObject`
class. The selected event fields and helper parameters are `NotNull`, with no
individual nullable attributes. The earlier raw comparison failed for all
nine owner members because the candidate reported `Unknown` instead of
`NotNull` (see `/tmp/recovery-v1560-results/DataObject-slice-comparison.json`).
The corrected nullable context passed the strict raw comparison
(`/tmp/recovery-v1587-results/DataObject-slice-comparison.json`): raw and
semantic equality, with all 251 leaf mutations rejected. These edits change no
runtime logic; the preexisting file's declaration-only edits are N/A for line
coverage. The initial nine-member failure remains retained evidence.

`Guidance/` retains full canonical v10.0.0 source and the MIT license; `Guidance/SOURCES.md` records exact URLs and SHA-256 pins.
`GenuineCaller/` compiles against genuine WindowsDesktop 10.0.13 reference assemblies supplied via `OfficialReferenceDirectory`.
`CallerHost/` executes that caller against the six physical candidate assemblies and guards their loaded paths and reports SHA-256 hashes.
`FocusedTests/` reuses that caller for owner identity, Bubble registration, typed helper metadata, real raises, multicast, duplicate add/remove, nulls, and unsupported elements.
Fixture runtime is pinned to .NET 10.0.13 with roll-forward disabled. Platform WindowsBase reference displacement is disabled.

`Metadata` reuses FullMetadata. `event-owner-slice <full-raw-input> <slice-output>` selects exactly three fields and six methods,
rejecting missing or duplicated selected members and preserving raw metadata without normalization.
Keep full raw DataObject observations separately; full DataObject metadata is expressly not accepted by this fixture.

Private helper dispatch follows canonical UIElement helpers for UIElement and ContentElement, including null element parameter `d`
and unsupported DependencyObject ArgumentException behavior even with a null handler.
Canonical UIElement3D dispatch is absent because that type is unavailable here; no UIElement3D support is claimed.

Coverage must include the whole new `src/RPF.PresentationCore/DataObject.Events.cs`, with a goal of at least 98%.
`changed-lines.json` marks the entire new file; the preexisting file's declaration
edits are excluded as non-executable.
No other production implementation, producer claim, documentation acceptance, or API completeness claim is authorized by this fixture.

## Source behavior and documentation scope

The guide is `docs/dataobject-event-registration.md`. The root archive seal is **ACCEPTED**.

Final evidence under `/tmp/recovery-v1587-results/`:

- `owner-focused-second-launcher/`: all three tests passed, zero skipped, exit
  code 0 without timeout.
- `owner-whole-source-coverage-second.json`: the entire new event source passed
  with 37/37 executable lines and 8/8 branches covered (100% for both), exceeding
  the 98% goal.
- `owner-caller-launcher/`: the separate official WindowsDesktop 10.0.13
  reference caller passed against the six physical candidate assemblies, with
  loaded-path guards and SHA-256 hashes.
- `DataObject-slice-comparison.json`: raw and semantic equality passed for the
  selected nine members, with all 251 leaf mutations rejected.

The earlier `owner-focused-launcher/` result (2/3 passing tests) is retained
history. Its registration assertion in `GenuineCaller/Contracts.cs` incorrectly
expected `Unknown` nullability (`oblivious signature`); official raw metadata
establishes `NotNull`. The corrected assertion passes in the final focused run.
The earlier failure does not represent a remaining production defect or final
acceptance evidence.

All three identifiers register with `DataObject` as original owner and
`RoutingStrategy.Bubble`. Their handler types are respectively
`DataObjectCopyingEventHandler`, `DataObjectPastingEventHandler`, and
`DataObjectSettingDataEventHandler`. Each matching Add/Remove pair accepts a
`DependencyObject element` and its typed handler, then delegates to instance
registration on a `UIElement` or `ContentElement` (including derived types).

Both private dispatch helpers first reject a null element with
`ArgumentNullException` parameter name `d`, even with a null handler. An
unsupported non-null `DependencyObject` throws `ArgumentException` without a
parameter name, even with a null handler. On a supported element, instance
handler validation rejects a null handler with `ArgumentNullException`
parameter name `handler`. Canonical guidance includes a further `UIElement3D`
branch; that type is absent here.

The three fields and six helpers register and attach handlers; they do not
establish an editor clipboard event producer or native clipboard engine.
Neither integration nor the full DataObject API is accepted by this scope.

Durable accepted evidence: [sealed archive](../../docs/validation/dataobject-events-2026-10-17/evidence.tar.gz), [SHA-256 manifest](../../docs/validation/dataobject-events-2026-10-17/SHA256SUMS), and [root dossier](../../docs/validation/dataobject-events-2026-10-17/README.md). Receipts listed above are retained inside the archive under `results/final/`; `/tmp` paths identify their original execution locations. The independent seal verified the outer archive checksum, every inner checksum, actor/runner/tool binary pins, and all nine selected production-source comparisons.
