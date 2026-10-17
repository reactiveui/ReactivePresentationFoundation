# Actual-source promotion and replay transition V623 — applied, acceptance pending

The byte-pinned transition is applied: 21 V482 sources copied into actual src (eight replacements, thirteen additions), NOTICE provenance appended, and owner-transition.patch applied to Guard, Frozen, Gate and owner records while preserving genuine fixture pins and coverage settings. The original product project strict-built all four TFMs with zero warnings and errors (`/tmp/manipulations-actual-v623/build.log`). The fresh actual net10.0 actor is `/tmp/manipulations-actual-v623/bin/Release/net10.0`, with generated PDB sources under `/tmp/manipulations-actual-v623/obj/Release/net10.0`.

V620 candidate replay passed six tests and all 11,684 observations, all three exact typed comparisons, complete restoration and live lineage (exit 0, all restoration flags true, restorationErrors empty in `/dev/shm/rpf-manipulations-v620-result-restoration.json`). V633 candidate whole-owner Gate passed 1,139/1,139 lines and 503/506 branches; ManipulationSequence has 237/240 branches (98.75%). Candidate evidence does not establish fresh actual-source replay.

Actual net10.0 metadata passes both strict modes for 15 types and 171 rows (`/tmp/manipulations-v643-net10.0-{compare,compare-source}.json`). Against the unchanged net10.0 canonical, net8.0, net9.0 and net11.0 retain strict FAIL outputs with 42 native BCL referenceAssembly.version differences each; names and counts match. No normalization or waiver applies, and cross-framework exact net10.0 metadata is not claimed. Fresh actual-source behavior, coverage and restoration remain PENDING. The accepted ledger remains 74 rows; the additional 97 await separate actual-source acceptance.

The operation and build recipes below retain the reviewed transition requirements. The source copy, NOTICE append, strict actual build and owner patch are completed steps; do not reapply them blindly.

## Exact source operation

`PROMOTION.tsv` is a byte-pinned mapping: **21 copies, eight replacements and thirteen additions**, producing 22 whole compilation owners with retained actual `Manipulator2D.cs`. Twenty copied owners are executable; `Manipulations2D.cs` is the zero-executable enum. Keep `Manipulator2D.cs` byte-identical at SHA256 `16c1adc7b9d3405280bf98cb6bb05dac907643cbe4ab61b6be197bad1e381326`. No copy of that file is needed. The eight replacement names are InertiaExpansionBehavior2D, InertiaParameters2D, InertiaRotationBehavior2D, InertiaTranslationBehavior2D, InertiaValidation, ManipulationParameters2D, ManipulationPivot2D and Manipulations2D. The thirteen additions are the remaining manifest entries.

Reuse the complete authored C# bytes from each mapped V482 source. Do not edit APIs, member bodies, headers, whitespace, encoding, helpers or attribution during promotion. V482/SOURCE-INVENTORY.tsv retains original V451/V452/V453 draft origins, origin hashes and repair lineage; preserve that file, INPUTS-original-v482.sha256, INPUTS.sha256 and repair receipts. The accepted product DOTNET-WPF-LICENSE.txt, project license packing and root LICENSE remain intact. Every candidate source retains the Chris Pulman and .NET Foundation notices. `notice-lineage.patch` only appends explicit provenance; it preserves every accepted NOTICE byte and does not assert new acceptance.

For any repeat transition, after the candidate run exits independently verify its successful complete behavior, restoration, metadata and coverage receipts and immutable actor/runner/fixture/source hashes. If any gate fails, HOLD promotion and preserve the failure. Recheck every source hash and destination-before hash in PROMOTION.tsv, all 13 ABSENT destinations and the unchanged Manipulator hash against the now quiescent tree. Any mismatch requires a new reviewed plan. Archive pretransition bytes and receipts outside the repository before making edits.

Stage all 21 exact copies and the reviewed NOTICE update in an isolated worktree or external prepared tree first. Review the full diff and verify each staged source SHA256 equals its manifest source pin. Stop all observers/builds before applying the complete staged change to actual src in one quiescent transaction; ordinary 21-file copying is not filesystem-atomic. Keep a rollback snapshot for all eight replaced files and NOTICE, and remove all thirteen additions on rollback. No build or replay may observe a partially copied tree. No copy script is supplied that can accidentally mutate the live tree.

## Fresh actual-project build

`ActualProductSources.targets` selects no replacement sources. It removes old repository bin/obj compile entries caused by moving output roots and writes the real product's final Compile inventory. It preserves SDK generated sources at the fresh external root. Review this small import before use. The fixed path below is also pinned by owner-transition.patch; it MUST be absent before the run. If occupied, choose another fresh absolute path and amend/review the exact three generated-document paths in Guard and Gate before strict harness builds. Do not relax matching to arbitrary generated files.

```sh
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
# Require /tmp/manipulations-actual-v623 does not exist, then create it.
mkdir /tmp/manipulations-actual-v623
dotnet build /workspace/ReactivePresentationFoundation/src/RPF.Input.Manipulations/RPF.Input.Manipulations.csproj \
  -c Release -m:1 --disable-build-servers -p:UseSharedCompilation=false \
  -p:BaseIntermediateOutputPath=/tmp/manipulations-actual-v623/obj/ \
  -p:MSBuildProjectExtensionsPath=/tmp/manipulations-actual-v623/obj/ \
  -p:BaseOutputPath=/tmp/manipulations-actual-v623/bin/ \
  -p:CustomAfterMicrosoftCommonTargets=/workspace/ReactivePresentationFoundation/validation/ManipulationsActualPromotionV623/ActualProductSources.targets \
  > /tmp/manipulations-actual-v623/build.log 2>&1
```

Require strict success under unchanged repository analyzers, warning policy, signing, identity and all four TFMs; no TargetFramework override. Inspect each V623CompileInventory.txt: exactly the 22 actual hand-authored src owners plus normal SDK-generated inputs; no V482 Sources, old bin/obj, draft, duplicate or substitute project. Re-run the existing all-15 canonical metadata comparator for all 171 declaration rows, including all 74 accepted rows and exactly 97 newly supplied rows, in both previously checked modes and the 904 controls. Preserve complete outputs and actor DLL/PDB hashes/MVIDs for each framework. Do not substitute a source-text/API-count check for that comparator. The build/import has executed successfully as recorded above; retain this command as the reproduction recipe.

## Guard, fixture and coverage transition

For any repeat transition, only after the live run exits review/apply `owner-transition.patch` against current V495 inputs; fail on drift. It changes Guard.Owners and Coverage/Gate expected owners and the executable owner list from V482 paths to actual src paths; the zero-executable enum list changes likewise. Context Manipulator2D remains unchanged. Frozen.OwnerListHash and NonExecutableListHash are recalculated from exactly those lists; ContextListHash remains unchanged. The three generated-document pins in both Guard and Gate move to the exact fresh build root. These are ownership/path changes only: 20 whole executable owners still require >=98% lines AND branches jointly and per file; all helpers remain counted. Zero-executable enum status must be proven again by the actual PE/PDB; unchanged Manipulator context stays context. No product filter or denominator change.

Do NOT replace Frozen.FileListHash or any original genuine closure/caller/runtime/reference/envelope/rows pins, RowCount or return/throw counts. The original 7,476 inertia + 4,128 manipulation + 80 supplement observations remain 11,684, byte-identical. Keep caller-only exclusions and SkipAutoProperties=False and the exact existing coverage configuration hash. Original fixture availability failures and raw diagnostic stacks remain evidence. Do not regenerate or rewrite genuine expected outputs using an RPF run.

Launcher.Program.cs Sources already inventories actual src recursively, V482 recursively, root files, all V495 inputs, V556 geometry and V605 orientation source/README, and paired PDB documents. Retain this broad inventory, restoration snapshots and runtime lineage checks; do not delete historical V482 inventory merely because actual owners moved. Update V495 README to distinguish the completed candidate result from pending actual replay and refresh its PREPARED.sha256 only after all final reviewed edits, preserving the previous pin/bytes in the external transition record. New README and owner/Guard/Frozen/Gate bytes must be frozen before rebuilding launcher and focused runner. V645 refreshes source-only manifests for the actual-source collection. ScopeMetadata.Verify already remains mandatory inside Guard.Sources; do not weaken it.

The fresh actual actor was built from src as recorded above. For reproduction, build a fresh actual actor from src; never relabel, copy-path-patch or reuse the draft actor DLL/PDB as an actual actor. New PDB document paths and source checksums require fresh pairing verification. Use its net10.0 output directory as CandidateDir/actor for fresh independent runner/launcher output trees and a fresh receipt/results/coverage prefix. Reuse the immutable reviewed genuine master directory without modification. Follow the unchanged V495 README commands for strict launcher/runner builds, launch and standalone Gate, replacing only actor/output roots. Include the current six-test mixed profile (one complete triple genuine replay plus five owned geometry units); do not merge profiles or copy old raw coverage. Recheck dependencies select this exact new actor, canonical assembly identity/signing and live PID/start-tick lineage.

Require complete parent and focused exact replay, zero projected differences in all three corpora, all 11,684 ordered unique records, immutable input/full-byte/manifest/binding/managed-source restoration, zero caller instrumentation and a standalone actual-source Gate PASS. Retain original raw Cobertura and new paired DLL/PDB/source receipt hashes. Every executable sequence point must map to src owners, with the exact three generated-document exceptions limited to nonexecutable sources. Retain failures even if a later run passes.

## Evidence and final acceptance boundary

Preserve V524/V547/V579 raw failures and all existing failure descriptions. V579 inertia diagnostic-shape failure remains a failed historical collection; V612 offline recompare and subsequent runtime success are separate evidence. Do not rewrite a failed runtime claim as PASS based on offline comparison. V620 passed as recorded above; retain its separate candidate evidence. Preserve its raw runtime/coverage/restoration evidence before changing guarded sources.

After fresh actual metadata + behavior + whole-file coverage pass, root may review the exact 97-row ledger/provenance update separately. Packaging, fresh package consumers and other repository acceptance requirements remain independent; none are inferred here. Large artifacts stay external (/tmp or established evidence storage); this capsule contains only small instructions, mapping and reviewable patches.
