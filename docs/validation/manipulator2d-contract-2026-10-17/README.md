# Manipulator2D bounded contract acceptance — 2026-10-17

Root verified the fourteen declared public rows of `System.Windows.Input.Manipulations.Manipulator2D` against the retained official reference and the unchanged genuine public caller. The net10.0 product passed both strict metadata modes, all 17,088 ordered genuine cases, and the whole-new-file coverage gate: **25/25 lines and 10/10 branches (100% each)**. This meets the required 98% line and branch thresholds separately, both per whole new source file and in aggregate.

The sole new executable owner is `src/RPF.Input.Manipulations/Manipulator2D.cs`, including its private finite-value helper. The accepted type is a mutable sequential sealed value type with no implemented interfaces. The declaration scope is one constructor, ten methods including six accessors and two operators, and three properties. The canonical assembly identity is `System.Windows.Input.Manipulations, Version=10.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089`, full ECMA public key `00000000000000000400000000000000`. Product **public-signing does not establish a Microsoft private-key signature**. See [owner identities](inputs/product-source-owner-identity.json).

| Gate | Root observation | Retained evidence |
|---|---|---|
| Strict net10.0 product build V382 | PASS, 0 warnings/errors, 4.08s | `build-and-metadata-logs.tar.gz`, `artifacts/manipulator-product-v382/build.log` |
| net8.0 / net9.0 / net11.0 | BUILD ONLY, each 0 warnings/errors; 5.57s / 4.66s / 4.30s | Same archive, `build-net*.log` |
| Strict metadata V375 | PASS in `--compare` and `--compare-source`; no owner exemptions, exact full key | Same archive, `artifacts/manipulator-metadata-v375/` |
| Metadata helper controls | PASS: 91 saved negative controls independently rejected in both modes; repeat extraction byte-identical; self/owner/hash/11 unsupported-argument checks | [Preparation receipt](evidence/metadata-preparation-receipt.json), `metadata-preparation.tar.gz` |
| Genuine V376 availability | PASS: all ten public-operation availability rows; original caller and host builds each 0 warnings/errors | `complete-frozen.tar.gz`, `frozen/capture/availability.raw.json` and original build logs |
| Genuine full V376 | PASS: 17,088 unique ordered cases, 12,528 returns and 4,560 expected throws in invariant/en-US/fr-FR/tr-TR culture pairs | Same archive, `frozen/capture/genuine-full.raw.json` and `frozen/derived/` |
| Actual V384 with V385 focused runner | PASS: one unfiltered TUnit test, no skips, 12s 773ms; unchanged original caller | `actual-receipts.tar.gz`, `evidence/run-tunit.stdout.txt` |
| Complete actual comparison | PASS: exact case IDs/order/counts and every behavioral field, zero differences | [Comparison receipt](evidence/run-audit.json.comparison.json) |
| Actual lifecycle guards | PASS: all source/actor/Frozen bytes, SHA256/MVID, paired PDB source checks, explicit deps bindings and pristine files restored; 14 live samples and independent process lineage | `actual-receipts.tar.gz`, `run-manifest.json`, `run-audit.json`, `run-process-tree.json`, `run-restoration.json` |
| Whole new source coverage | PASS: 25/25 lines, 10/10 branches; complete actual paired-PDB executable start-line representation; no missing lines or exclusions | [Coverage gate](evidence/coverage-gate.json), raw `evidence/raw.cobertura.xml` in actual archive |

The initial V380 strict product build failed five style/analyzer diagnostics. The first focused-runner build failed CS0229 (`Assembly` ambiguity). Both original failures remain in the logs archive; the fixed V385 focused build passed with 0 warnings/errors in 3.95s, and the launcher build passed with 0 warnings/errors in 3.31s. Failures are not counted as passes.

## Oracle, comparison and coverage boundaries

The official **reference is Desktop 10.0.13**, SHA256 `fa0996b72be0c7f2359f4e44105cef4fc8254d65c1360bb9f53052440d5b9c55`. The separate executable **genuine runtime is Desktop 10.0.12 win-x64**, SHA256 `f5382c746f519157a90306b0dac265bf6c00179c4f3117ff9b76c35556c574e7`. Availability was actually established on the Linux host before full capture. Reference version and executable runtime patch level are deliberately recorded separately. Canonical JSON SHA256 is `aa3e26eedf5578a35e1ae86e634febb6f6ac3af02e21386d72210f9e95438937`.

The caller was originally compiled only against official references, never against product source. Actual execution reused its original DLL/PDB bytes. The complete original envelope, pure returned JSON string, ordered case IDs and full raw diagnostics are retained. Equality compares all results, float bits, exception types/messages/HResults/parameters/ActualValue bits and recursive diagnostics. Its sole projection ignores the `stack` value only inside an exact typed nine-field diagnostic object (`type`, `message`, `hresult`, `parameter`, `actualValue`, `stack`, `inner`, `loaderExceptions`, `aggregateExceptions`). Exactly **4,608 stack fields** were projected; the raw genuine and candidate stacks remain intact. No case or other field was normalized.

The process receipt contains a late `/proc/500840/environ` access-denied diagnostic after that process became a zombie. Earlier independent live observations captured the complete kernel PID/PPID/start-tick lineage and the two receipt bindings; restoration and the required lineage gate passed. This diagnostic is retained unchanged.

Coverage is enforced on the complete new product file, including its private helper, and all whole new owners jointly. Raw collector context also includes caller/harness code (151/174 lines, 57/92 branches); those context totals are retained and are not the product-file denominator. The gate uses the actual canonical PE and paired portable PDB, verifies source checksums and requires every visible product sequence-point start line in the unchanged raw report. The accepted struct contributes executable methods; its empty interface list supplies no declaration exclusion.

This evidence establishes this bounded `Manipulator2D` contract on net10.0. It does **not** establish the complete Manipulations assembly, inertia, native Windows manipulation behavior, package delivery, SDK integration, release acceptance, or runtime/metadata parity on net8/net9/net11. The proposed twenty-first package has a separate V383 integration draft and remains a separate gate.

## Durable receipts and exact Frozen restoration

All retained files are covered by [SHA256SUMS](SHA256SUMS). The archives contain:

- `complete-frozen.tar.gz`: **the entire** original `/workspace/scratch/manipulator-v384/frozen` tree with no exclusions, including no `bin`/`obj` exclusions. It retains the original genuine runtime closure, official reference, caller/host artifacts and paired PDB documents, original capture sources/logs/guards, original full observations, derived unmodified rows/IDs, `PROVENANCE.md`, and its original `SHA256SUMS`. No extra raw runtime-binary copy is stored outside this archive.
- `actual-receipts.tar.gz`: complete original `evidence/`, including raw candidate observations, raw Cobertura, original audit/manifest/process/restoration receipts, stdout/stderr and TUnit JSON/HTML reports.
- `metadata-preparation.tar.gz`: complete original preparation tree, all 91 fixtures, both independent invocations per control, stderr/stdout and the successful preparation receipt.
- `build-and-metadata-logs.tar.gz`: exact initial/pinned metadata, original canonical/candidate metadata JSON, both actual strict comparison receipts, original product build failures/successes and all genuine/actual orchestration logs.
- `source-at-validation.tar.gz`: original source and README bytes before these documentation status edits: every source/root file enumerated in the actual source guard, metadata/genuine helper source and records, preparation scripts, cohort guidance/license/provenance, product project/license/notice and ECMA public-key build inputs. Source bin/obj are omitted from this source capsule only; the complete Frozen archive has no such omissions. The upstream 20MB source archive is referenced by its recorded hash/provenance and is not duplicated.

[Archive verification](evidence/archive-verification.md) records an independent extraction, exact directory/file inventory equality, full tar comparison and all original Frozen content checks. [Archive members](inputs/complete-frozen.archive-members.txt), [relative inventory](inputs/complete-frozen.relative-inventory.txt) and the byte-identical [Frozen manifest](inputs/Frozen-SHA256SUMS) are retained. Original Frozen manifest SHA256 is **`9cf5dea157f6a649e1835136617a8da1f8490943e9385a01fab1662f418733e5`**, the unchanged `Shared/Frozen.cs` pin.

From this documentation directory, choose a fresh external directory and verify before using the fixtures:

```sh
sha256sum -c SHA256SUMS
manipulator_restore=$(mktemp -d /workspace/scratch/manipulator-restored-XXXXXX)
tar -xzf archives/complete-frozen.tar.gz -C "$manipulator_restore"
cmp inputs/Frozen-SHA256SUMS "$manipulator_restore/frozen/SHA256SUMS"
sha256sum "$manipulator_restore/frozen/SHA256SUMS"
find "$manipulator_restore/frozen" -type d -printf '%P/\n' -o -printf '%P\n' | LC_ALL=C sort > "$manipulator_restore/inventory.txt"
cmp inputs/complete-frozen.relative-inventory.txt "$manipulator_restore/inventory.txt"
cd "$manipulator_restore/frozen"
sha256sum -c SHA256SUMS
```

Use `$manipulator_restore/frozen` as the fixture root; keep `capture/`, `derived/`, `pdb-documents/`, `PROVENANCE.md` and `SHA256SUMS` at exactly their archived relative paths. Do not replace the frozen caller, rebuild its original projects, filter files or regenerate the pinned manifest. Its nested original manifests contain historical absolute paths; the top-level Frozen manifest uses portable relative paths and authenticates all nested originals. Original raw receipts also intentionally retain original absolute paths.

The source capsule preserves the original harness README bytes because V376 `PREPARED.sha256` and the actual source guard include them. These leading README status updates intentionally leave those historical pins unchanged. Reproduction should use the source capsule in an isolated checkout with its original README bytes, the retained official reference/runtime inputs and the original preparation instructions. It must create fresh actor/runner/launcher/evidence trees and establish new receipts; the archived successful receipts describe only their original run. Later source/documentation changes cannot be covered by relabeling the old run. This documentation followup performed archive/checksum/inventory work only, with no new build, test or runtime execution.
