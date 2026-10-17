# Ribbon package integration: verified Linux profile (2026-10-17)

**Result: PASS for the focused integration scope.** The actual compiled `InspectPackages` and `Release` CLIs passed an unfiltered 19/19 TUnit collection against the locally packed 20-package profile `0.1.0-preview.0.515`. The pre/post evidence guard verified the inputs and both CLI actor assemblies (`post-inputs.json` has `verified: true`). The exact changed executable code measured 26/26 lines and 42/42 branches, both 100%, above the 98% gate.

This result covers package-set inspection, Ribbon identity checks, Extensions payload approval checks, release package selection, version planning, and the tested command shape. It does **not** establish signing or signature trust, publishing, a genuine official Extensions consumer, a full SDK build, Windows coverage, or all-RID native completeness.

## Pack and inputs

The pack used all 20 independently expected package IDs at `0.1.0-preview.0.515`. Its before and after HEAD receipts both contain `1df055c4fae4d16bb373b18ad08050cba291ba45`. The pack command explicitly used the partial-native profile: 2 of 12 native libraries and 1 of 6 Servo adapter assets were available, for Linux only, with no external browser engine. This is a deliberately bounded local package profile, not a claim of complete platform assets.

The positive inspection used the actual 20 locally packed packages, all four Ribbon target assets, LICENSE, package READMEs, icon, and the documented `--allow-partial-native` contract. The unchanged official `System.Windows.Extensions` payloads at all four target frameworks were present in the positive feed and excluded from the release owned-payload selector.

## Actual CLI integration and test results

The standalone net11 TUnit apphost ran unfiltered and invoked the separately built `InspectPackages.dll` and `Release.dll` entry points. The test did not copy product source into the test assembly or call private product helpers. Actor source, portable PDB document checksums, PDB identity, actor DLL hashes and MVIDs were recorded; the collector report and `post-inputs.json` preserve the pre/post integrity evidence. The collection log reports 19 total, 19 passed, 0 failed, 0 skipped.

The 19 cases comprise one complete-feed positive; ten malformed Ribbon/package negatives; two unapproved Extensions payload negatives (changed hash and wrong path); four release package-set rejection cases; one actual version-plan check; and one owned-payload selection/command-shape check. Malformed package files are copied validation fixtures. The negative Extensions inputs preserve the authentic assembly metadata while introducing only the stated hash or path change. No original package was edited.

Linux fixture-only `dotnet nuget verify` and `osslsigncode verify` recorders validated the verifier command protocol and extracted payload hashes. The owned-payload observation shows the selector including Ribbon's actual DLLs and canonical owned-name alternatives while excluding official Extensions assets, third-party payloads, and unrelated paths. The recorder results are command-shape and selector evidence only: they do not validate package signatures, trust, timestamps, signing credentials, or publishing.

An initial v353 run had 18/19 cases pass. The remaining verifier case bypassed the fixture’s `PATH` recorder and reached NuGet’s genuine unsigned-package rejection. Its retained raw log and gate receipt show the failure (24/26 lines and 28/42 branches). v356 launches the focused apphost directly and requires the fixture-only verifier protocol; the complete v356 run passes. Both attempts' original reports, observations, guard receipts, and logs are retained in the evidence archive, with raw coverage and report payloads compressed without editing their contents.

## Coverage scope

The exact changed-code receipt selects the changed executable lines in `tools/InspectPackages.cs` and `tools/Release.cs`, including the complete new first-party-name and Ribbon identity helpers, the changed Extensions SHA256 comparison, and the release owned-payload predicate. The gate result is 26/26 executable lines and 42/42 branches. This is coverage for the selected changed executable code, not whole-file or whole-tool coverage. Build's added package-ID registration and SDK fixture registration are data changes without new executable branches; the source guard records them, and they are not counted as executable coverage.

The product tools were built as actual CLIs with matching portable PDBs. Evidence binds each PDB checksum to the exact tool source. The source snapshots, diff and changed-lines manifest used for the review are archived alongside the test helper and integrity guard.

## Evidence map

The records under `evidence/` are checksummed by `SHA256SUMS`.

- `pack-v337/`: pack log (gzip-compressed byte-for-byte copy) and matching HEAD receipts.
- `source-final/`: final `Build.cs`, `InspectPackages.cs`, and `Release.cs` snapshots; baseline, integration diff, changed-lines manifest, and focused test/guard source.
- `validation-v356/`: passing inputs and post-guard receipts, changed-code coverage receipt, raw observation JSON files, and gzip-compressed TUnit and Cobertura reports.
- `validation-v353/`: retained initial failing inputs and post-guard receipts, coverage receipt, raw observation JSON files, and gzip-compressed TUnit and Cobertura reports.
- `cli-logs/`: v353 and v356 collection, gate, and post-check logs, gzip-compressed without changing their original bytes.

The in-tree harness remains at `validation/RibbonPackageIntegrationV321/`; its result summary is at that directory's README. A separate 30-row Ribbon metadata gate and the 20-profile consumer compile/runtime cohort remain separate validation work. The consumer cohort is not represented by this result.
