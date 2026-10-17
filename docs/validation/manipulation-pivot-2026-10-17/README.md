# Verified manipulation pivot cohort — 2026-10-17

Root's V474 execution accepts the bounded manipulation pivot source contract in `System.Windows.Input.Manipulations`: both strict metadata modes pass, all **1,476 ordered genuine-oracle rows** match, and the independent whole-file gate passes **23/23 lines and 10/10 branches**. This record establishes Linux/net10.0 actual-source acceptance. Preparation READMEs in the unchanged source capsules describe their earlier HOLD state.

| Type | Declared public/protected rows | Shape |
| --- | ---: | --- |
| `ManipulationParameters2D` | 0 | Abstract base; internal executable constructor |
| `ManipulationPivot2D` | 10 | Sealed; public constructors and X/Y/Radius properties, including accessors |
| `Manipulations2D` | 8 | Flags enum; zero executable methods |

These **18 rows** bring the accepted source total to **74 of 171** strict owner rows: 14 Manipulator2D, 42 inertia parameter/behavior rows and this cohort. The remaining **97 processor/event rows are not accepted by this record**. No new packages, additional target-framework execution, SDK integration, whole-assembly coverage or release acceptance follows. The [earlier package integration](../manipulations-package-integration-2026-10-17/README.md) covered only the older 14 Manipulator2D rows. Manipulation/inertia processors, events, native manipulation and gesture handling remain unsupported.

## Strict metadata and controls

The official Desktop **10.0.13 reference** PE SHA256 is `fa0996b72be0c7f2359f4e44105cef4fc8254d65c1360bb9f53052440d5b9c55`; canonical JSON SHA256 is `ca41c5b4b7aecf759d59069236469c7500d54dae6db441bceb01856747776d32`. The unchanged [reproduction receipt](evidence/metadata-v427/reproduction-receipt.json) records two byte-identical extractions, three types, 18 rows and **379 negative controls independently reinvoked in both modes**, with no owner exemptions. Historical preparation language does not supersede the actual [strict compare](evidence/history-v435-v468/metadata-compare-pinned.json) and [strict source compare](evidence/history-v435-v468/metadata-compare-source-pinned.json), both PASS with no differences. The actual extraction is retained beside them.

The archive SHA256 is `d62a22cee0d47cf2952a6ee1e06cdb0c25fc1cc233586bed96cb447dfa5a2707`; original/restored decompressed tar-stream SHA256 is `55ab34864ea5e7a984fd1a901bbba72730a2b68a31616af59eeb992efa4ae412`. Original control archives remain at [controls.tar.gz](../../../artifacts/pivot-metadata-v427/retained-controls/controls.tar.gz). This dossier retains the original/restored tar-stream and archive hash proofs without duplicating the archive or changing existing metadata records. Canonical identity is version `10.0.0.0`, neutral culture, public-key token `b77a5c561934e089`; public signing establishes compatibility identity, not Microsoft provenance.

## Genuine capture and actual replay

The unchanged reference-built V413 public-only caller and host use the distinct official Desktop **10.0.12 win-x64 runtime** PE SHA256 `f5382c746f519157a90306b0dac265bf6c00179c4f3117ff9b76c35556c574e7` as the genuine executable oracle. Reference PE and runtime PE have separate roles. [Source provenance](evidence/source-frozen/validation/ManipulationPivotParityV413/Guidance/PROVENANCE.md) identifies upstream MIT source, reference/runtime origins and acquisition hashes. Guidance was never compiled into the oracle or used to derive expectations from the actual actor.

The complete original frozen capture is `/workspace/scratch/pivot-v442/frozen`. Frozen inventory SHA256 is `e1312f7fe783106db581db20aae69c2b1164a4bc9802746020057a33c1efe146`; original raw-envelope SHA256 is `509825dc25e976d6f77414a3139001171ced21fce357ed9eb50b8a5cf916166d` and pure original result SHA256 is `580c05bb7cbe2318c9802f9a5eb44817e38a139e301622e63c20704fa5a115d5`. Its original envelope, exact ordered IDs, original inventories, source documents and frozen SHA inventory are retained here, with large JSON compressed without changing decompressed bytes. The runtime/host/caller binaries remain at the full frozen location rather than being duplicated in this compact dossier. Original capture is `artifacts/pivot-v413-genuine-001`; actual actor is `/workspace/scratch/pivot-v435-producer/actor`.

The [V474 exact comparison](evidence/actual-v474/pivot-v474-result-audit.json.comparison.json) passes **1,476 returns, zero outer throws and zero differences**. Expected setter exceptions remain nested observations. Exactly **1,444 diagnostic stack projections** are ignored; no behavioral row or exception/state field is removed. Raw diagnostics remain in the compressed genuine and candidate JSON.

The retained [manifest](evidence/actual-v474/pivot-v474-result-manifest.json), [in-process audit](evidence/actual-v474/pivot-v474-result-audit.json), [live kernel process tree](evidence/actual-v474/pivot-v474-result-process-tree.json) and [restoration receipt](evidence/actual-v474/pivot-v474-result-restoration.json) jointly bind the real test process through the live collector and launcher to the real producer. The source guard, full recursive file/byte inventories, PE/PDB and source bindings, immutable manifest, exact frozen replay and complete restoration all pass; exit 0 alone is not sufficient evidence.

## Historical failures and instrumentation diagnosis

V442 and V460 returned all 1,476 rows but each comparison retained **2,028 NaN-bit differences**. Their failed comparisons and selected build/collection/gate logs remain under `evidence/history-v435-v468/`; these failures are not silently replaced by success. The V443 diagnostic source capsule and original diagnostic logs document the investigation. Profiler instrumentation of the frozen caller changed constant folding and therefore signaling-NaN observations. This is a caller instrumentation diagnosis, **not a product NaN fix**.

V474 uses the **same actor, exactly unchanged frozen caller and unchanged genuine goldens**. Its sole assembly exclusion is the caller, under literal coverage settings SHA256 `7231657ae5d37fba89e64bb1fb30fbab705e61e40717714d8164671852fb94d9`. Every RPF product owner remains included; excluded product files: **zero**. The independent gate verifies zero caller packages/classes/instrumented lines in raw coverage, complete paired PDB executable source lines and branches, and actual source hashes for every paired PDB document.

V468's whitespace-sensitive configuration validation failed before collection. V474's initial focused build omitted required properties in the root command and failed; its retained corrected build passes with **zero warnings and zero errors**, followed by the successful collection and independent gate. This documentation pass changes no harness, coverage setting, caller, product source, frozen input or expected result.

## Complete-file coverage

| Complete new owner | Covered/total lines | Covered/total branches |
| --- | ---: | ---: |
| `ManipulationParameters2D.cs` | 2/2 | N/A (zero branches) |
| `ManipulationPivot2D.cs` | 21/21 | 10/10 |
| `Manipulations2D.cs` | N/A | N/A (PE-proven zero executable methods) |
| Joint executable total | **23/23 (100%)** | **10/10 (100%)** |

The [independent gate](evidence/actual-v474/pivot-v474-gate.json) enforces at least 98% lines **and** branches jointly and per complete new executable file, including the internal base constructor. It uses unchanged raw Cobertura and actual paired PE/PDB/source evidence. Six pre-existing owners are unenforced context; entire collection context is 23/160 lines and 10/62 branches. Those totals do not establish assembly-wide coverage. Metadata, behavior and coverage are separate gates.

Measured product PE SHA256 is `7e1556320239cc8c4f58232288808453e2dfcedc36a1255779c580cc0a937c4e`, PDB SHA256 `5a4684e2e14ad59fe0499b217ed996694fe77336c8c2addbba14772783c68170`, MVID `3a3f4506-66f8-40b0-a92b-fb3573380305`. Raw Cobertura SHA256 is `a151e263ca112d97d5db2c29a4fa2f1c900d1574d04d25149ab2d3548bdcd077`.

## Retained evidence and verification

`evidence/source-frozen/` contains complete readable V401, V410, V413, V427, V430 and V443 source capsules, excluding generated bin/obj trees, plus collection-era product source and notices. Their original internal inventories and preparation documents remain byte-exact historical records. `SOURCE-SHA256SUMS` pins every retained source-capsule byte. `evidence/genuine-v413/` contains original capture reports, checks and compressed raw JSON; `evidence/frozen-v442/` retains provenance, frozen inventories, ordered IDs and original PDB source documents. `evidence/metadata-v427/` preserves canonical extraction/control receipts and archive hash proofs. `evidence/actual-v474/` holds all V474 receipts/build logs and compressed actual candidate/raw coverage. `evidence/coverage-v474/` retains compressed HTML/TUnit reports. `SHA256SUMS` covers every curated evidence file and documentation/secondary inventory; `RAW-SHA256SUMS` independently pins every decompressed large artifact.

From this directory, verify without rebuilding:

```sh
sha256sum --check SHA256SUMS
sha256sum --check SOURCE-SHA256SUMS
find evidence -name '*.gz' -exec gzip --test {} +
while read -r expected archive; do
    actual=$(gzip -dc "$archive" | sha256sum | cut -d ' ' -f 1)
    test "$actual" = "$expected" || exit 1
done < RAW-SHA256SUMS
jq -e '.result == "PASS" and .memberRows == 18 and .negativeControlCount == 379 and .canonicalTwiceByteIdentical' evidence/metadata-v427/reproduction-receipt.json
jq -e '.result == "PASS" and .sourceDeclaredOwnerExempt == false and (.differences | length == 0)' evidence/history-v435-v468/metadata-compare-pinned.json evidence/history-v435-v468/metadata-compare-source-pinned.json
jq -e '.pass and .rows == 1476 and .returns == 1476 and .throws == 0 and .diagnosticStacksIgnored == 1444 and (.differences | length == 0)' evidence/actual-v474/pivot-v474-result-audit.json.comparison.json
jq -e '.ExitCode == 0 and .exactFrozenReplayPassed and .fullBytesRestored and .sourceUnchanged and .manifestUnchanged and .bindingsRestored and .managedRestored and .pairedSourcesRestored and .frozenRestored and .coverageSettingsRestored and .callerUninstrumented and (.restorationErrors | length == 0)' evidence/actual-v474/pivot-v474-result-restoration.json
jq -e '.pass and .aggregate.lines == 23 and .aggregate.coveredLines == 23 and .aggregate.branches == 10 and .aggregate.coveredBranches == 10 and .callerInstrumentation.pass and .callerInstrumentation.instrumentedCallerLines == 0 and all(.areas[] | select(.enforced); .pass)' evidence/actual-v474/pivot-v474-gate.json
```

A fresh execution must use external output directories, the preserved public-only caller and genuine inputs, all required build properties and literal pinned coverage settings, and must recheck all source/PE/PDB/frozen guards and complete launcher/restoration receipts. Follow the retained V413/V427/V430 source READMEs, preserving original failures and unfiltered reports. This documentation pass performs no build, runtime execution, metadata extraction or Git operation.
