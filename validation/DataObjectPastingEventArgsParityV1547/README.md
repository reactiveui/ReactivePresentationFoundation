# DataObject pasting event arguments parity fixture

## Scope

This fixture targets PresentationCore's `System.Windows.DataObjectPastingEventArgs` and `DataObjectPastingEventHandler`. It covers the event-data primitive, its selected object and format, inherited cancellation, and direct typed handler dispatch. Accepted frozen v1560 root results are recorded below. The scope does not include an automatic paste or clipboard engine.

## Reference inputs

`Guidance/DataObjectPastingEventArgs.cs.txt` retains the complete canonical dotnet/wpf v10.0.0 implementation and delegate. `Guidance/SOURCES.md` records its origin and digest, and `Guidance/LICENSE.TXT` retains the license. `GenuineCaller` requires genuine WindowsDesktop 10.0.13 `ref/net10.0` assemblies through `OfficialReferenceDirectory`. The genuine official-reference caller was compiled and executed against the candidate. This is not a Windows runtime replay.

## Fixture structure

- `Metadata` uses the shared full metadata comparison infrastructure.
- `GenuineCaller/Contracts.cs` supplies reusable behavior checks compiled against the official references.
- `CallerHost` invokes those checks against the candidate and checks that the required assemblies load from the physical candidate directory.
- `FocusedTests` exposes the behavior groups and physical closure check through TUnit against the candidate closure.
- `changed-lines.json` identifies the two production files for scoped coverage tooling.

## Behavior covered

Construction checks null validation order and parameter names, rejection of an empty format before data access, the one-argument presence check, absent-format rejection, source exceptions, initial object identity, selected format, drag/drop state, event identity, and initial cancellation state.

Mutation checks distinguish the immutable original reference from the replaceable selected object. Replacement uses `GetFormats(false)`, rejects null or empty arrays, preserves prior state on failure, and selects the first element without a presence check, including a null first element. Format assignment checks the current object's one-argument `GetDataPresent`, preserves the prior format on rejection or exceptions, and permits an empty string when that presence check succeeds. Cancellation remains set after repeated cancellation, changes to `Handled`, and later object and format assignments.

Dispatch checks the exact `DataObjectPastingEventHandler` cast, sender and argument identity, repeated invocation after cancellation, and failures for incompatible or null delegates. Production-data cases exercise valid replacement and failed replacement with an empty `DataObject`.

## Verification status

Accepted frozen v1560 root evidence:

- The strict fifth build passed with 0 warnings and 0 errors in 85.96 seconds; the candidate comprises six modules and 1,103 PDB sources.
- `DataObjectPastingEventArgs-comparison.json` reports raw and semantic equality and rejection of all 319 leaf mutations. `DataObjectPastingEventHandler-comparison.json` reports the same equality and rejection of all 159 leaf mutations.
- The genuine WindowsDesktop 10.0.13 reference caller was compiled and executed against the candidate. `DataObjectPastingEventArgsParityV1547-focused-launcher/receipt.json` records exit code 0 with no timeout; its stdout reports 5 passed, 0 failed, and 0 skipped on actual .NET 10.0.13.
- `DataObjectPastingEventArgsParityV1547-whole-source-coverage.json` reports 29/29 executable lines and 10/10 branches, both 100%, for the whole arguments source file. `changed-lines.json` selects both production files with no ranges; the delegate declaration has no executable lines, so its coverage is N/A and the report contains only the arguments file.

The receipts currently reside in `/tmp/recovery-v1560-results`. The root evidence dossier and archive seal are accepted.

Durable accepted evidence: [sealed archive](../../docs/validation/dataobject-events-2026-10-17/evidence.tar.gz), [SHA-256 manifest](../../docs/validation/dataobject-events-2026-10-17/SHA256SUMS), and [root dossier](../../docs/validation/dataobject-events-2026-10-17/README.md). Receipts listed above are retained inside the archive under `results/initial/`; `/tmp` paths identify their original execution locations. The independent seal verified the outer archive checksum, every inner checksum, actor/runner/tool binary pins, and all nine selected production-source comparisons.
