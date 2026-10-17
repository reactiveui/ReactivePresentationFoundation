# Additive owner admission V711 — prepared source recipe

Status: not executed. Root alone builds, runs tools and tests, or invokes Git. No Microsoft implementation bodies are inspected. This capsule does not modify frozen V134 files or claim inventory results.

Start with `/tmp/inventory-v681-recipe.md` through creation and validation of `expanded-inputs.json`, **before audit or summarize**. Keep its source capture, producer originals/frozen identities, closed build receipt, tool/runtime/resolver guards and genuine reference pins. Use a new output directory. Do not publish or replace historical baseline pointers.

The historical-compatible manifest has six physical candidate assemblies. The expanded manifest has eight, admitting these two exact producer outputs from `/tmp/rpf-pack-v668`:

* `src/RPF.Input.Manipulations/bin/Release/net10.0/System.Windows.Input.Manipulations.dll`
* `src/RPF.Ribbon/bin/Release/net10.0/System.Windows.Controls.Ribbon.dll`

Both manifests retain the identical canonical 22 reference file identities. The expected denominator remains 2,428 reference types and 37,100 declaration rows, to be verified after each audit. The eight-owner scope is new; no previous percentage is recalculated or relabeled. Matching metadata declarations does not certify complete types or functional parity.

## Required root-supplied admission dataset

Only after the fresh producer finishes successfully, root supplies `owner-admission-inputs.json`. Never derive expected hashes from files at admission time. Structure:

```json
{
  "producerCommit": "FULL_COMMIT_FROM_SUCCESSFUL_FRESH_PRODUCER",
  "producerBuildExitCode": 0,
  "buildReceipt": {"path":"ABSOLUTE_CLOSED_LOG", "sha256":"PIN", "bytes":1},
  "sourceEvidence": [{"path":"ABSOLUTE_SOURCE_OR_SOURCE_MANIFEST", "sha256":"PIN", "bytes":1}],
  "owners": [
    {"owner":"System.Windows.Input.Manipulations", "project":"RPF.Input.Manipulations", "original":{"path":"/tmp/rpf-pack-v668/src/RPF.Input.Manipulations/bin/Release/net10.0/System.Windows.Input.Manipulations.dll","sha256":"PIN","bytes":1}},
    {"owner":"System.Windows.Controls.Ribbon", "project":"RPF.Ribbon", "original":{"path":"/tmp/rpf-pack-v668/src/RPF.Ribbon/bin/Release/net10.0/System.Windows.Controls.Ribbon.dll","sha256":"PIN","bytes":1}}
  ]
}
```

Source evidence must link each admitted owner to its fresh producer source, not just an old baseline. Record actual package/feed receipts separately if cited. The successful build correspondence is a root prerequisite; hashes alone cannot prove it.

## Admission before any scanner invocation

Using the `guard` and `verify` functions in the V681 recipe, root implements these fail-closed steps in order (shell/jq orchestration only; no new scanner):

1. Require build exit zero, exact full captured producer commit, nonempty source evidence, exactly the two owner/project/path triples above, unique owner names, unique physical original paths, valid 64-character hexadecimal SHA-256 strings and positive byte lengths. Reject unexpected owner names and aliases. Require base manifest candidate filenames to be exactly `RPF.Core.dll`, `RPF.WindowsBase.dll`, `WindowsBase.dll`, `PresentationCore.dll`, `PresentationFramework.dll`, `System.Xaml.dll`, once each.
2. Verify the dataset file against a root-pinned external guard; validate every `buildReceipt`, `sourceEvidence` and `owners[].original` guard with V681 `verify`. Verify all existing base manifest guards. Match source evidence pins to the frozen capture provenance's `sources` entries (or a guarded source manifest linked there); reject a missing owner/source link. Require the admission build receipt to identify the successful closed producer log already captured by V681.
3. Preserve the six-owner manifest as `historical-compatible6-inputs.json`. Copy each admitted original into fresh `owner-products/<owner>.dll` without overwriting. Immediately compare the copied SHA and bytes with its pinned original guard. Archive the unchanged admission dataset and its guard. Emit `owner-provenance.json` linking each owner/project, original guard, frozen guard, source evidence, captured provenance guard, full commit and build receipt. Guard this new provenance.
4. Produce `expanded8-inputs.json` from the six-owner manifest by appending precisely two `{role:"rpf", requireReferenceAssembly:false, file:FROZEN_GUARD}` candidates and admission dataset/provenance guards to `evidence`. Keep every original evidence guard. Do not change `reference`, resolver directory or control inventory path. Check candidate count 8 and unique candidate filenames/paths. Compare the complete `.reference` arrays of both manifests for equality and compare their guards with V134's canonical 22 pins.
5. Verify every reference/candidate/evidence guard in both final manifests before counting, and again after each tool run. Preserve original and frozen owner guards in final stability checks. Freeze output guards only after every command and check succeeds.

Before proceeding, exercise admission-only negative controls against temporary copies of the dataset: nonexistent original path; one changed SHA nibble; duplicated owner entry (including a renamed path). Each must return nonzero **before copying/admission and before invoking audit, planner plan or summarize**. Record command, exit status and rejection reason. Do not reuse counts from rejected runs. No existing historical receipt is evidence these controls ran.

## Root-only count commands after successful admission

For each manifest, use distinct new audit, worklist and summary paths. The existing V134 planner and audit remain unchanged:

```bash
"$dotnet" "$audit" "$manifest" "$auditOut"
"$dotnet" "$planner" plan "$auditOut" "$manifest" "$worklist"
# V134's count implementation is retained verbatim. Its hardcoded scope text
# is intermediate only and must not be published as the eight-owner summary.
"$dotnet" "$capture" summarize "$auditOut" "$intermediateSummary"
jq --slurpfile m "$manifest" '
  .candidateAssemblyCount = ($m[0].candidate|length) |
  .scope = "22 canonical reference assemblies; \(.candidateAssemblyCount) physical RPF candidate assemblies; metadata-only declared rows including accessors. No functional parity percentage." |
  .scopeVersion = (if .candidateAssemblyCount == 6 then "historical-compatible6" else "explicit-expanded8-V711" end) |
  .certifiedCompleteTypes = 0
' "$intermediateSummary" > "$summary"
jq -e '.referenceTypes == 2428 and .allReferenceRows == 37100' "$summary"
```

Require manifest length to be exactly 6 or 8 before this summary wrapper. Keep the raw intermediate summary under an explicitly labeled internal path for reproducibility; do not present its hardcoded six-owner wording as the expanded scope. Archive both final manifests, summaries, worklists, audit artifacts, pre/post guards, source and archive owner provenance, and negative-control receipts. Report scope change alongside any later counts; this preparation contains no inventory claim.
