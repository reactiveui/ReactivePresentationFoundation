# Manipulations package integration: verified Linux profile (2026-10-17)

**PASS for the focused package CLI and consumer profiles; product acceptance remains HOLD.** The actual `InspectPackages` and `Release` CLIs passed the unfiltered 50/50 TUnit collection against the genuine locally packed twenty-one-package set at `0.1.0-preview.0.525`. The selected changed tool code passed 43/43 executable lines and 56/56 branches (100% each). The separate actual-package consumer profile completed all 60 cases: twelve restore/build/run/publish/published-run cases and forty-eight SDK evaluation-only cases.

These results cover the `Manipulator2D` value contract's package integration. Manipulation/inertia processors, events and gestures remain unsupported. Loader validation is separate and pending; this record makes no passing loader claim. Windows WPF compilation/runtime, the full SDK suite, complete native assets, signing/trust and release publication remain HOLD.

## Pack and provenance

The actual feed contains the independently enumerated twenty-one expected IDs, including `RPF.Input.Manipulations`, at one version. The pack's before/after HEAD receipts both record `388b28294157256545a5d814bfa822e905642d17`. Integration source was dirty relative to that HEAD: this is **not** a claim that the commit alone produced this exact cohort. The retained before/after source manifests match byte for byte across 1,484 inputs; native input manifests also match. Exact final tool, SDK, leaf-package and registration input snapshots, scope pins and prepared V383 patches are archived separately. Root reconciled the retained final-baseline.diff with the pinned changed-code ranges and complete selected-PDB proof; see evidence/scope-review.md.

The pack deliberately used `--allow-partial-native`: 2/12 core/window native libraries and 1/6 first-party Servo adapters, all Linux x64. External Servo engines are not bundled. This local pack does not satisfy the six-RID release completeness gate.

The new package contains exactly the canonical four `lib/{net8.0,net9.0,net10.0,net11.0}/System.Windows.Input.Manipulations.dll` assets. Actual consumer preparation verified the assembly name, version `10.0.0.0`, neutral culture, full ECMA public key `00000000000000000400000000000000`, PublicKey flag, target framework, BCL-only references, absence of PInvoke, one public type and fourteen declared public member rows. Four actual producer DLL/PDB pairs, with source-document checksum and package-entry equality proof, are bound by `producer-v405/producer.json` and the consumer's `producer-proof.json`. This is narrow leaf producer provenance, not whole-product source-to-package proof.

The previous twenty-package version-515 feed remains byte-preserved at `artifacts/historical-package-feeds/ribbon-v515/`, with its original SHA256 manifest also copied here. Its former mutable `artifacts/packages` replay location is retired. Original historical evidence and the frozen v404/v408/v389 inputs remain retained at their recorded paths; no original receipt was rewritten to point at the new feed.

## Actual CLI collection and retained failure

The v408 standalone net11 TUnit apphost invoked separately built actual CLIs from `/workspace/scratch/manipulations-toolchain-v393/`. The test assembly does not compile the tool sources or invoke private helpers. Inputs bind DLL/PDB SHA256, MVID, matching portable-PDB source checksums, harness source, pristine fixtures and package bytes. The pre/post guard passes with `verified: true`; launch and kernel lineage records accompany the raw report.

The 50 cases comprise the previous nineteen Ribbon/Extensions/release cases adapted for twenty-one packages, twelve Manipulations package/owner/identity/malformed-PE negatives, eighteen exact-path negatives, and one additional Release duplicate-file negative. Positive inputs use actual package bytes. Synthetic public metadata PEs and archive mutations are confined to copied negative fixtures. Path cases remove or duplicate each canonical target asset, add lib/tools/ref/runtimes assets, and vary path/filename/extension case. The exact expected rejection diagnostics remain asserted.

The earlier v404 collection is retained: 49/50 cases passed, while the duplicate-ID fixture could reach the wrong-owner check first because it changed the ID on a Manipulations archive. The fixture was repaired by copying the actual Core archive over the copied Reactive archive. This creates a genuine duplicate ID without an unrelated payload-owner error; the expected `Unexpected or duplicate package:` diagnostic was unchanged. The fresh unfiltered v408 rerun passed 50/50. Both attempts retain raw reports, observations, input/post receipts, coverage and logs. The v404 coverage gate already passed 43/43 lines and 56/56 branches; coverage alone did not erase its failed assertion.

Fixture-only `dotnet nuget verify` and `osslsigncode verify` recorders prove the verifier command protocol and exact selected payload digest multiset, including all four actual Manipulations assets and exclusions for official Extensions and third-party payloads. Kernel parent/executable observations bind the recorders to the fixed apphost. They do not establish signatures, trust, timestamps, credentials, real signing or publishing.

## Coverage scope

The one unmerged v408 Cobertura report passes the 98% changed-code threshold at **43/43 lines and 56/56 branches**. The pinned selection includes the entire `ManipulationsPackageInspector.Validate`, `ManagedAssemblyInspector.ValidateManipulations` and `IsSupportedAssemblyName` helpers, inserted managed-owner/name branches and call, package-set edits, and the whole `Release.OwnedPayload` and `IsCanonicalManagedPayload` helpers. No source/member exclusions or narrowed covered-only ranges are used. `pdb-visible-lines.json` confirms every visible selected portable-PDB sequence-point start line appears in the report, with no omissions. Build and SDK registration data are retained as inputs rather than invented executable coverage.

This is coverage of the selected changed tool code. It does not establish 98% coverage of entire tools, the SDK, all product code or all package behavior. The separate strict fourteen-row API and 17,088 genuine-oracle behavior results are not counted here.

## Actual package consumers and SDK evaluation

The authoritative v389 `post-inputs.json` reports `IMMUTABLE_INPUTS_PASS`, `COMPLETE_60_CASE_PROFILE`, 60 required/completed cases, no missing cases, and `ProductAcceptance: HOLD`.

| Profile | Cases | Verified execution |
| --- | ---: | --- |
| Direct PackageReference | 4 | Restore, build, run, publish, published run |
| Actual RPF.Sdk with ordinary Version | 4 | Restore, build, run, publish, published run |
| Actual RPF.Sdk with real central package management/VersionOverride | 4 | Restore, build, run, publish, published run |
| Portable UseWPF app/library × Version/CPM | 16 | Evaluation only |
| WindowsWpf UseWPF app/library × Version/CPM | 16 | Evaluation only |
| Command-line global Windows-TFM normalization to Portable app/library × Version/CPM | 16 | Evaluation only |

Every profile covers net8.0, net9.0, net10.0 and net11.0. The twelve executed cases are lean BCL-only projects with `UseWPF=false` and an explicit Manipulations reference. They pin actual nupkg/cache bytes, compiler references, deps ownership, output/runtime assembly identity, package-entry equality and consumer DLL/PDB source checksums. Their public-call smoke checks include mutation, equality/hash/default/signed zero and rejected NaN/infinity updates with state retention.

The forty-eight SDK cases use actual packaged SDK imports and verify automatic Manipulations selection, backend app/library conditions, metadata and framework normalization. Their receipts explicitly set `Compiled=false` and `Executed=false`. Portable WPF bootstrap compilation/execution, native Windows compilation/design-time/runtime and whole SDK integration are outside those results.

## Evidence map and verification

[SHA256SUMS](SHA256SUMS) binds this record and every archived evidence file. Raw report XML, HTML and TUnit JSON are gzip-compressed byte-for-byte copies; source capsules remain readable. Large package archives, actor binaries, caches, binlogs and build outputs are retained at their original recorded paths rather than duplicated here.

- `evidence/harness-frozen/`: unchanged V388/V389 source and preparation READMEs plus V383 patches, captured before this status record was added. Those preparation READMEs remain historical preparation instructions, not current result summaries.
- `evidence/source-final/`: exact final guarded tool, SDK, package, registration and harness inputs; `frozen-source-capture.sha256` binds both readable source capsules.
- `evidence/manipulations-package-feed-v395/`: actual pack log, HEAD and 1,484-source/native before/after guards.
- `evidence/validation-v408/` and `validation-v404/`: passing and initial failing CLI reports, coverage/proof/input/post receipts and all observations, including verifier protocol/lineage.
- `evidence/manipulations-package-cli-v388/` and `manipulations-toolchain-v391/`: original build, prepare, collection, gate and post logs/exit receipts. Loader-launcher build logs, if present, are build evidence only.
- `evidence/consumer-v389/`: authoritative complete post receipt, preparation/producer proof, sixty case receipts and curated readable command/input/resolution/runtime logs. `manipulations-consumer-v389/` holds the original coordinator logs.
- `evidence/producer-v405/`: producer manifest and hashes of the four retained actual DLL/PDB pairs.

From this directory, root can verify the compact archive without rebuilding:

```bash
sha256sum --check SHA256SUMS
sha256sum --check evidence/frozen-source-capture.sha256
find evidence -name '*.gz' -exec gzip --test {} +
jq -e '.verified == true' evidence/validation-v408/post-inputs.json
jq -e '.summary.total == 50 and .summary.passed == 50 and .summary.failed == 0' evidence/validation-v408/test-summary.json
jq -e '.passed and .lines.covered == 43 and .lines.total == 43 and .branches.covered == 56 and .branches.total == 56' evidence/validation-v408/changed-code-coverage.json
jq -e '.allVisibleSelectedPdbStartLinesReported and all(.actors[]; .omitted | length == 0)' evidence/validation-v408/pdb-visible-lines.json
jq -e '.Status == "IMMUTABLE_INPUTS_PASS" and .CompletedCaseCount == 60 and (.MissingCases | length == 0) and .ProductAcceptance == "HOLD"' evidence/consumer-v389/post-inputs.json
cmp evidence/manipulations-package-feed-v395/source-before.sha256 evidence/manipulations-package-feed-v395/source-after.sha256
cmp evidence/manipulations-package-feed-v395/native-inputs-before.sha256 evidence/manipulations-package-feed-v395/native-inputs-after.sha256
```

Replay requires the unchanged original frozen input paths, actual packages/actors and corresponding source/pin guards. Root owns builds, scope reconciliation and fresh replay; see the archived V388 README and V389 HANDOFF for the original command recipes. A fresh result must retain failures and new input/post receipts, and must preserve all stated scope limits.
