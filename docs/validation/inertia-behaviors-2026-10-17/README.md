# Verified inertia parameter and behavior quartet — 2026-10-17

Root's independent V417 execution accepts the bounded inertia source contract in `System.Windows.Input.Manipulations`: strict canonical metadata passes in both modes, all 4,492 ordered genuine-oracle behavior rows match, and each complete new source file passes the independent 98% line-and-branch gate. The retained receipts below establish these results on Linux/net10.0. Historical source-preparation READMEs in the frozen capsules remain unchanged; their HOLD language describes preparation before these executions.

| Type | Declared public/protected rows | Shape |
| --- | ---: | --- |
| `InertiaParameters2D` | 0 | Abstract class; internal constructor; no public/protected constructor |
| `InertiaExpansionBehavior2D` | 19 | Sealed; public parameterless constructor; six read/write float properties |
| `InertiaRotationBehavior2D` | 10 | Sealed; public parameterless constructor; three read/write float properties |
| `InertiaTranslationBehavior2D` | 13 | Sealed; public parameterless constructor; four read/write float properties |

The three behaviors derive from the scoped base in the canonical owner, version `10.0.0.0`, neutral culture, public-key token `b77a5c561934e089`. Property accessors count toward the **42 rows**. Together with the pre-existing 14 Manipulator2D rows, current source has **56 rows** in this owner. Public signing preserves compatibility identity without establishing Microsoft provenance.

Behavior acceptance covers initial values and exact float bits, finite initial velocities, finite nonnegative desired values, initial radius at least one, signed zero, rejection before any state change, and equality-sensitive desired-target/deceleration resets. It establishes no inertia or manipulation processor, events, native manipulation or gesture support. The earlier [twenty-one-package version-525 integration record](../manipulations-package-integration-2026-10-17/README.md) includes only the older 14 rows. No new quartet package delivery, four-target-framework execution, assembly-wide coverage, SDK integration, signing or release claim follows from this record.

## Strict metadata and retained failures

The canonical V399 extraction uses official Desktop **10.0.13 reference** PE SHA256 `fa0996b72be0c7f2359f4e44105cef4fc8254d65c1360bb9f53052440d5b9c55`. Canonical JSON SHA256 is `e6e13c99fb79b2b972edf729fac53876d9c041a4ee6109d5746e60d29a62aaab`; two extractions are byte-identical. The [preparation receipt](evidence/metadata-v399/reproduction-receipt.json) records PASS, four types, 42 rows, **893 negative controls independently reinvoked in both modes**, 1,806 invocation records, eleven unsupported argument forms, both expected-hash guards and **zero owner exemptions**. Its preparation-only limitation remains accurate for that receipt; actual acceptance is established separately by V417.

Both final actual comparisons pass with no differences and `sourceDeclaredOwnerExempt=false`: [--compare](evidence/actual-v417/metadata-compare-fixed.json) and [--compare-source](evidence/actual-v417/metadata-compare-source-fixed.json). The actual extraction is [retained](evidence/actual-v417/actual-metadata-fixed.json). The strict engine source and frozen reference inventory are retained in the readable source capsule.

The full initial [product build log](evidence/actual-v417/product-build.log) records **37 analyzer errors**. The first repaired build passes with zero warnings/errors. Its strict metadata comparison then fails with **18 getter attribute differences** caused by compiler-generated attributes on implicit getters, recorded in both original comparison receipts. Explicit `get => field` getters remove those differences without an exemption. The [final product build](evidence/actual-v417/product-build-metadata-fixed.log) passes with **0 warnings and 0 errors**, followed by the two final strict passes. The initial failures remain evidence and are not replaced by the later successes.

The generated controls originally occupied about 137 MB. Root retained their exact original tar stream as [controls.tar.gz](../../../artifacts/inertia-metadata-v399/retained-controls/controls.tar.gz), then retired only the generated controls directory. Original/restored tar-stream SHA256 values both equal `1ee0650c5248e324c3fa2fbb72e58b620e585c33f4385c5c11ca45ff4ddd3151`; archive SHA256 is `7da4caef6a9f03f823d908b1787f812f8876f6de41b8a0e40d0030a3ccf5bc76`. The preparation receipt was preserved unchanged. This compact dossier copies the receipt and archive hash proofs without duplicating the archive or regenerating controls.

## Genuine capture and actual replay

V398's unchanged public-only caller compiles against official Desktop 10.0.13 references. Its genuine executable oracle is the distinct Desktop **10.0.12 win-x64 runtime** PE SHA256 `f5382c746f519157a90306b0dac265bf6c00179c4f3117ff9b76c35556c574e7`. The reference and runtime serve different roles. [Unmodified upstream guidance and provenance](evidence/source-frozen/validation/InertiaBehaviorParityV398/Guidance/PROVENANCE.md) identify their origins, source and resource licensing. Guidance is never compiled into an oracle.

The genuine capture establishes availability with **17 public operations**, followed by **4,492 ordered rows**, 1,123 per invariant/en-US/fr-FR/tr-TR culture pair. The matrix includes defaults; all 13 setters over 26 exact float patterns and three seeded histories; individual histories; ordered reset pairs; whole-object lifecycles; and expansion-axis histories. Each state records every public float property, invariant text and exact IEEE bits. Rejected assignments preserve nested exception diagnostics, complete before/after states and recovery sequences.

Root created a complete independent frozen byte copy at `/workspace/scratch/inertia-v417/frozen`. The frozen inventory pin is `3b6dcc67e0cd2400c2563a889b9a309d550fe63f4628a3e9110e30e510d0b922`. Original raw-envelope SHA256 is `0789516e441ab9fbf9bf1c9a803c51ad1484aa46e9ffd0bfc853848fe850b63b`; original pure-result SHA256 is `87d210550b7982036833528cd9b79d45172aa65edb5a6a14b374867be96b40ed`. The full frozen SHA inventory, provenance, ordered IDs and original-capture inventory are retained under `evidence/frozen-v417/`.

The [actual comparison](evidence/collection-v417/inertia-v417-result-audit.json.comparison.json) passes exact ordered replay: **4,492 outer returns, zero outer throws and zero differences**. Expected setter exceptions are nested observations inside those successful outer calls. Exactly **3,596 diagnostic stack projections** are ignored; this is the sole diagnostic projection, not discarded behavioral rows or ignored exception/state fields. Original stack diagnostics remain in raw evidence.

The [launcher manifest](evidence/collection-v417/inertia-v417-result-manifest.json), [live kernel process lineage](evidence/collection-v417/inertia-v417-result-process-tree.json), [in-process audit](evidence/collection-v417/inertia-v417-result-audit.json) and [restoration receipt](evidence/collection-v417/inertia-v417-result-restoration.json) independently bind the actual test process to the launcher. The manifest includes 1,208 whole-product source files and 333 file entries. The receipts establish full recursive file sets/bytes/SHA256, paired source documents, MVIDs, bindings, manifest and Frozen restoration, with exit 0, no timeout and no restoration errors. Process exit alone is insufficient.

After all accepted collection and coverage, root deduplicated the byte-identical immutable JSON at original `artifacts/inertia-v398-genuine-001/genuine-full.raw.json`, frozen `capture/genuine-full.raw.json` and frozen `derived/genuine-full.envelope.json` as three hardlinks to one original inode. Their distinct paths now share storage; they are not independent stored copies. [The retained deduplication hashes](evidence/actual-v417/immutable-json-dedup.sha256) establish identical bytes at all three paths. Runtime, caller PE/PDB and source copies remain separate. [The full frozen post-deduplication check](evidence/actual-v417/frozen-after-dedup-check.log) rechecks every inventory entry successfully. No capture or expected result was recomputed from the actual actor.

## Coverage of complete new files

The [independent coverage gate](evidence/coverage-v417/coverage-gate.json) requires at least 98% lines **and** branches jointly and for each of all five complete new owners. It uses unchanged raw Cobertura and actual paired PE/PDB/source evidence, with no partial regions, exclusions, filters or private hooks. All paired PDB executable start lines are represented; every PDB document has a source SHA256. The abstract base's internal constructor remains executable enforced code.

| Complete new file | Covered/total lines | Covered/total branches |
| --- | ---: | ---: |
| `InertiaParameters2D.cs` | 2/2 | N/A (zero branches) |
| `InertiaExpansionBehavior2D.cs` | 46/46 | 12/12 |
| `InertiaRotationBehavior2D.cs` | 23/23 | 6/6 |
| `InertiaTranslationBehavior2D.cs` | 30/30 | 8/8 |
| `InertiaValidation.cs` | 11/11 | 16/16 |
| Joint new-file total | **112/112 (100%)** | **42/42 (100%)** |

The old whole `Manipulator2D.cs` is explicitly unenforced context (0/25 lines, 0/10 branches in this collection). The entire collection records 286/348 lines and 148/184 branches as unenforced context. These totals do not establish a 98% whole-assembly result. Metadata, exact behavior replay and coverage are separate acceptance gates.

The measured actual PE is SHA256 `796a5b9c11876f98863d8f158dde2dba08424e70fd7e0b5ea6f3ba2e4fe741e8`, paired PDB SHA256 `89a8b89fcf5e8b0ad54bf2c159469f569da9e045f8ce726fdb04b6da14c043f4`, MVID `286c66a1-781b-4ad8-87be-f67e0660ace2`. Raw Cobertura SHA256 is `cc3cad838070655ff6f925323f7caabc40659abc7981880b605f5fae7aeeaa83`.

## Evidence and verification recipe

`evidence/source-frozen/` contains readable complete V398 caller/capture/guidance, V399 metadata helper and V400 freeze/launcher/focused/gate source capsules, the collection-era product owner sources and repository build inputs. Preparation READMEs are historical snapshots. `evidence/actual-v417/` preserves every original root build, freeze, comparison and collection log/exit. `evidence/genuine-v398/` retains original capture reports and checks, with raw JSON gzip-compressed byte-for-byte. `evidence/collection-v417/` retains original manifest/comparison/process/restoration receipts and compressed actual candidate. `evidence/coverage-v417/` retains the original gate and compressed Cobertura, HTML and TUnit JSON. The unchanged preparation receipt and byte-exact controls archive hash proofs are under `evidence/metadata-v399/`; the controls archive stays at its linked original artifact path.

Large runtime, Frozen and runner directories remain at their original paths; this dossier does not duplicate the 37 MB raw envelope twice, the complete frozen runtime tree or the 54 MB runner. The single compressed raw-envelope copy, original raw hashes and full frozen inventory preserve the distinction. Original capture: `artifacts/inertia-v398-genuine-001/`; full root logs: `artifacts/inertia-actual-v417/`; preparation: `/workspace/scratch/inertia-metadata-v399-preparation/`; actual actor/launcher/runner/Frozen: `/workspace/scratch/inertia-v417/`; results: `/workspace/scratch/inertia-v417-results/`; launcher receipts: `/workspace/scratch/inertia-v417-result-*`.

From this directory, verify retained bytes and the key receipt predicates without rebuilding:

```sh
sha256sum --check SHA256SUMS
find evidence -name '*.gz' -exec gzip --test {} +
while read -r expected archive; do
    actual=$(gzip -dc "$archive" | sha256sum | cut -d ' ' -f 1)
    test "$actual" = "$expected" || exit 1
done < RAW-SHA256SUMS
test "$(sha256sum ../../../artifacts/inertia-metadata-v399/retained-controls/controls.tar.gz | cut -d ' ' -f 1)" = 7da4caef6a9f03f823d908b1787f812f8876f6de41b8a0e40d0030a3ccf5bc76
test "$(gzip -dc ../../../artifacts/inertia-metadata-v399/retained-controls/controls.tar.gz | sha256sum | cut -d ' ' -f 1)" = 1ee0650c5248e324c3fa2fbb72e58b620e585c33f4385c5c11ca45ff4ddd3151
jq -e '.result == "PASS" and .memberRows == 42 and .negativeControlCount == 893 and .controlsIndependentlyReinvokedInBothModes and .ownerExemptions == false' evidence/metadata-v399/reproduction-receipt.json
jq -e '.result == "PASS" and .sourceDeclaredOwnerExempt == false and (.differences | length == 0)' evidence/actual-v417/metadata-compare-fixed.json evidence/actual-v417/metadata-compare-source-fixed.json
jq -e '.pass and .rows == 4492 and .returns == 4492 and .throws == 0 and .diagnosticStacksIgnored == 3596 and (.differences | length == 0)' evidence/collection-v417/inertia-v417-result-audit.json.comparison.json
jq -e '.ExitCode == 0 and .exactFrozenReplayPassed and .fullBytesRestored and .sourceUnchanged and .manifestUnchanged and .bindingsRestored and .managedRestored and .pairedSourcesRestored and .frozenRestored and (.restorationErrors | length == 0)' evidence/collection-v417/inertia-v417-result-restoration.json
jq -e '.pass and .aggregate.lines == 112 and .aggregate.coveredLines == 112 and .aggregate.branches == 42 and .aggregate.coveredBranches == 42 and all(.areas[] | select(.enforced); .pass)' evidence/coverage-v417/coverage-gate.json
```

For a fresh execution, follow the complete root execution outline in the retained V398, V399 and V400 source READMEs, using new external directories and checking every exit. Preserve original captures, strict failures, successful comparisons, unfiltered raw reports and complete launcher receipts. A fresh collection must refreeze and repin final sources; this documentation pass performs no build, test, metadata extraction or Git operation.
