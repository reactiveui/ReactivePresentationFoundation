# Foundation ownership validation — 18 October 2026

**The scoped managed package and final tooling gates below pass; actual main net10.0 WindowsBase build, 759/759 tests, bounded source/output context binding and mechanical source-only archive checks pass. Fresh independent archive review V2901 and scoped managed acceptance pass. The complete 22-package native release, Windows execution and full WPF parity remain pending.** The source migration is installed in the main working tree, including the final Build loop and PackageProjectMap; this is scoped source acceptance, with package publication still pending. The evidence starts with root-produced isolated candidate `/tmp/rpf-foundation-inversion-v2556`, combining V2520/V2521, independent source review V2525, actual-source inspector split V2644 and Compatibility dependency fix V2657, then records later source-bound cohorts separately. See the [migration guide](../../foundation-ownership.md).

## Actual evidence

| Gate | Recorded result and scope |
| --- | --- |
| Strict four-TFM foundation producer | PASS: net8.0 V2594, net9.0 V2601, net10.0 V2575 and net11.0 V2603; strict builds, not a full runtime regression claim |
| Strict Compatibility V2666 | PASS for net8.0, net9.0, net10.0 and net11.0 after fresh restore with the ordinary output-free Facade project reference |
| V2579 actor/PDB coherence | Six DLL/PDB pairs and 1,161 retained source-document entries verified; module source counts: Core 8, System.Xaml 154, shim 5, canonical WindowsBase 124, PresentationCore 437, PresentationFramework 433 |
| Independent V2580 PE review | PASS for every accessible TypeDef, raw ExportedType and AssemblyRef in the supplied four-assembly inventories; not all private/internal TypeDefs or all members |
| Frozen old caller V2569/V2585 | Before and after PASS, 80/80; unchanged caller SHA-256 `0c82e7da61cfa30af30eb1bbb43a984695923c73878e5d3dbcc3bda686554b99`; same caller MVID and supplemental inputs |
| NumberSubstitution V2583 | Complete raw contract equals the pinned genuine contract without normalization; all nine earlier owner differences absent; receipt rejects 631 leaf and 301 cardinality mutations |
| Fresh package feed V2669 / graph gate V2688 | PASS for exact eight IDs at common version `0.0.0-preview.2669`, direct Compatibility → Facade/shim/PresentationCore edges, canonical/shim payloads and exactly four Facade placeholders with no Facade DLL |
| Package consumers V2675 | PASS for 16 positive CanonicalOnly/LegacyOnly/FacadeOnly/CompatibilityOnly build/reference/deps/publish inventories across .NET 8–11; four canonical-only PF-negative builds fail with expected CS0234. All 16 actual runtimes pass in V2715 using corrected V2695 sources, including all three real legacy PF forwarding routes |
| Actual-source inspector split V2644 / measured V2671 report / V2682 gate | PASS: PackageReadmeInspector 21/21 lines and 12/12 branches; FoundationPackageInspector 101/101 lines and 106/106 branches; combined 122/122 lines and 118/118 branches. This is scoped helper coverage, not whole-product coverage |

| Assembly | Before accessible definitions / raw exports | After accessible definitions / raw exports |
| --- | --- | --- |
| RPF.WindowsBase | 90 / 0 | 0 / 90 (88 Forwarder-bit rows; two nested zero-flag rows) |
| WindowsBase | 12 / 91 | 99 / 1 |
| PresentationCore | 402 / 2 | 403 / 2 |
| PresentationFramework | 365 / 9 | 368 / 6 |

All 90 old legacy names resolve to exactly one real accessible destination definition with unchanged definition flags: 87 in canonical WindowsBase and three in PresentationFramework. Canonical has the 87 migrated legacy definitions plus 12 former Facade definitions. All four assembly identities/full public keys retain their before identities. The extra PresentationCore definition is CharacterMetrics and is outside this inversion's baseline-route issue. No duplicate accessible type names were found across these four after assemblies.

These are accessible PE definition and raw exported-row inventories. They do not count every private/internal TypeDef or establish full private inventory equality. All 12 former Facade types are real definitions in canonical WindowsBase. The unsigned shim retains 90 exports, including 88 Forwarder-bit rows and two nested carriers whose flags are zero; counting only Forwarder-bit rows would omit two old names.

The three retired noncanonical WindowsBase routes are CornerRadius, Thickness and PropertyPath; their real PresentationFramework definitions preserve the old source hashes and the legacy shim routes. Canonical retains ContentPropertyAttribute's System.Xaml forward. Canonical has no PresentationCore/PresentationFramework/legacy-shim AssemblyRef; PresentationCore/PresentationFramework reference canonical and neither references the shim. This removes the WindowsBase-to-PresentationFramework back-edge. Existing PC/PF mutual forwarding references remain, so no whole-graph acyclicity claim follows.

## Package fix and coverage scope

Compatibility now uses an ordinary ProjectReference to the output-free Facade project, alongside its direct shim and PresentationCore references. Removing `ReferenceOutputAssembly="false"` restores NuGet's restore/pack dependency discovery; Facade itself suppresses compiler/build/reference output and target paths. No Facade DLL is fabricated, no package is manually repaired and the graph gate is not waived. V2669 is a freshly restored/packed feed after this source repair.

V2688 verifies exactly `RPF.Core`, `RPF.System.Xaml`, `RPF.WindowsBase.Canonical`, `RPF.WindowsBase`, `RPF.WindowsBase.Facade`, `RPF.PresentationCore`, `RPF.PresentationFramework` and `RPF.Wpf.Compatibility`. Eight checked IDs in this isolated feed do not mean the complete 22-package release has been produced or accepted.

Earlier V2639/V2641 coverage runs had empty/missing helper coverage and failed acceptance; they are not accepted evidence. V2671 supplies the measured actual-source report. Its initial gate run failed parsing the report's branch summary; the repaired V2682 gate accepts that same report with the counts above. This coverage does not establish runtime tests, SDK evaluation, all product lines, or complete API/behavior parity.

The current tooling source adds `RPF.WindowsBase.Canonical` to the 22 ordered package IDs in `tools/RPF.BuildTools/PackageProjectMap.cs`. Its three foundation mappings are canonical ID → `src/RPF.WindowsBase/RPF.WindowsBase.csproj`, legacy `RPF.WindowsBase` ID → `src/RPF.WindowsBase.LegacyShim/RPF.WindowsBase.LegacyShim.csproj`, and Facade ID → `src/RPF.WindowsBase.Facade/RPF.WindowsBase.Facade.csproj`; the other IDs retain their matching project names. `tools/Build.cs` uses this map in the actual private `PackProjects` loop. Production `PackSnapshot` calls it with `Run` after native/Servo validation and compiler publication, then configures samples. The runner parameter creates a recording boundary for testing the production loop; it adds no native prerequisite bypass. `tools/InspectPackages.cs` includes the canonical package, resolves the canonical/shim README project names, validates the three foundation payload/dependency contracts and treats Facade as dependency-only. `tools/Release.cs` requires the exact 22-ID release set, including canonical WindowsBase.

The historical V2814 all-new tooling gate **FAILED**: 178/182 lines (97.8%, below the required 98%) and 126/128 branches (98.4%). Its helper subset still passed at 122/122 lines and 118/118 branches; that subset cannot stand in for the all-new-code gate. The final fixture invokes the actual root-built `Build.dll` private production `PackProjects` loop with a recording runner and independently specified project paths. Actual V2827/V2828 runs check all 22 full ten-argument vectors, paths containing spaces, serial awaiting and propagation of the identical fourth-command failure with no later commands. They do not run `dotnet pack`, produce native packages or establish native release acceptance.

| Final current-source tooling measurement | Actual root-recorded result |
| --- | --- |
| Strict actual producer compile V2821 | PASS: actual file-based `dotnet build Build.cs` from the producer tools directory, 8.71 seconds; InspectorCoverage and ScopeGuard strict builds pass with zero warnings/errors |
| Actual-source recording-runner fixture | PASS: V2827 plain 1/1 (830 ms), V2828 covered 1/1 (1.098 s), restored 1/1 (641 ms); all 300 recursive DLL/PDB hashes restored and all 45 source pins verified |
| All-new tooling line coverage | PASS: 185/188 (98.4043%), meeting the 98% aggregate gate |
| All-new tooling branch coverage | PASS: 128/130 (98.4615%), meeting the 98% aggregate gate |
| PDB/source identity and complete changed-code scope guard | PASS: actual Build DLL CodeView/PDB identity and SHA-256 source checksum, all selected ranges and genuine sequence points present; V2832 independent final review PASS |

The final scope includes the changed Inspector and Release ranges, all of `PackageProjectMap.cs`, and `Build.cs:596–614`, including the orchestration await and moved sample-configuration points. Build lines 596, 598 and 599 remain uncovered, with 0/2 branches at 596; the real loop at 608–614 is covered. All nine genuine PDB sequence-point starts (596, 598, 599, 608, 609, 610, 611, 613 and 614) are present. The complete scope passes in aggregate: Inspector 136/136 lines and 122/122 branches, Release 9/9 and 0/0 branches (N/A), PackageProjectMap 33/33 and 4/4, Build 7/10 and 2/4. No per-file 98% claim follows. The two inspector helpers separately remain 122/122 lines and 118/118 branches, accepted by the repaired `/tmp/foundation-gate-repairs-v2620/CoverageGate/bin/Debug/net10.0/CoverageGate.dll`; the fixture-local old parser is unused. Historical V2765 README/ROOT-COMMANDS describe preparation and are superseded by the final manifest and V2821/V2827/V2828 receipts. V2832 independently reviewed the source, raw counts, source pins and restoration records.

Current tool source hashes are Build.cs `3e1faafad49f31ca785bb00e7a497dadd36c4ca7d5e225a2d452728fd485f7d3` and PackageProjectMap.cs `d2d7ae065d48d56d43341316180ae8ae36e1ec82dd60f5b6051a4f81d1ec4678`. Inspector/Release tests include exact duplicate-identity and empty-feed refusals; they do not establish a successful complete 22-package release validation.

## Actual live-main WindowsBase execution

| Gate | Actual result and scope |
| --- | --- |
| Build V2861 | PASS: `/tmp/foundation-main-v2861-windowsbase-tests-build/receipt.json`; actual main `tests/RPF.WindowsBase.Tests/RPF.WindowsBase.Tests.csproj`, Release/net10.0, external `/tmp/family-main-artifacts-v2772` output and source-proof targets argument. Exit 0, no timeout, zero warnings/errors; 171.9129816 seconds bounded-process time (MSBuild reports 168.24 seconds) |
| Regression V2866 | PASS: `/tmp/foundation-main-v2866-windowsbase-tests/receipt.json`; actual `RPF.WindowsBase.Tests.dll` executed from `/tmp/family-main-artifacts-v2772/bin/RPF.WindowsBase.Tests/release_net10.0`. Exit 0, no timeout; 759/759 tests, zero failures/skips; 2.5668291 seconds process time and 2 seconds 224 ms reported test duration |

These receipts establish actual main Linux/net10.0 build and regression execution. Root subsequently executed V2871 context preparation and the V2891 mechanical sealer. V2871 verified 2,445 current source/document pins and exactly 17 current physical output identities: six first-party DLL/PDB pairs, four dependencies and System.Windows.Extensions.dll. This is a bounded root source/output attestation, not independent managed PDB/source inspection or proof of historical runtime output bytes. It does not establish all-TFM main tests, Windows runtime behavior, a new package feed or a complete runtime/native/satellite inventory.

## Source-only archive and scoped acceptance

- Actual live-main build V2861, 759/759 regression V2866, bounded source/output attestation V2871 and mechanical archive/extraction checks V2891 are complete. Original V2579/V2669, integration V2734/V2745 and live-main cohorts retain their separate identities.
- The sealed [evidence.tar.gz](evidence.tar.gz) is 3,032,761 bytes, SHA-256 `4e7289d1dfac3d0c396fbeeded8bb3713c0158d3323d93ea2d4161f6f06a9100`; its [sidecar](evidence.tar.gz.sha256) identifies the same bytes. It contains 2,313 regular files, 2,312 payload hashes, 2,307 input-origin mappings and 920 explicitly omitted binary identities. Root completed mechanical membership, hash and extracted-payload checks. Source-only archival retains binary identities rather than executable payloads.
- Fresh independent extracted archive review V2901 passes. The companion records are [acceptance.json](acceptance.json) and [independent-review-v2901](independent-review-v2901/). The scoped managed foundation result is accepted; the earlier V2832 tooling review does not replace it.
- Complete twenty-two-package release, native RID payloads, genuine Windows runtime behavior, signing and complete WPF parity remain outside this result.

The archive is immutable. Its V2871 source/document pins describe the exact preseal snapshot, including then-pending acceptance text. This postseal public record supersedes those historical status statements without changing the archived snapshot or claiming that the archive pins these later documentation bytes. The accepted source is identified through repository history; no archive identity is changed.

New executable product code requires at least 98% line and branch coverage; zero branch denominator is N/A. The ownership evidence does not replace this gate. Historical 21-package receipts and the original NumberSubstitution dossier remain unchanged; their results belong to their frozen actors. Full historical-export/external closure, complete API/behavior parity, native Windows behavior, signing and full release acceptance are outside this scoped PASS.

The original V2579 actor and V2669 package feed predate the later V2734 integration. That producer includes the then-accepted drawing and dictionary source; live main has since gained FamilyTypeface, gradient and artifact-task changes. V2734/V2735/V2745/V2746 validate their pinned integration cohort and do not substitute for final live-main evidence. This documentation packet merges against root-reported main `05f64a0d`, preserving current FamilyTypeface navigation and existing gradient/artifact content; the foundation source installation is recorded separately from its original verification cohorts.

## Pinned evidence retained by root

| Artifact | SHA-256 |
| --- | --- |
| Before surface `/tmp/foundation-v2572-before-surface.json` | `47282fe0923c386d37e06fd0aeb49cf8bb39635503b264ba0db5416886019372` |
| After surface `/tmp/foundation-v2579-after-surface.json` | `d4ed792f7d77d38ff5528732a460c812f04ddde45d493624b38b73ce7db7b5dc` |
| PDB receipt `/tmp/recovery-v2579-results/pdb-review/identity-receipt.json` | `c88586f3ed53aec6ea40d149efe23ec77d81031a0f4004bba41e4b7d60237b31` |
| Legacy after receipt `/tmp/foundation-v2585-legacy-after/receipt.json` | `faebef11baf8c128c02217a94f29675c9742f97031c792bdd578afc7e8906afd` |
| Number candidate `/tmp/foundation-v2583-number-candidate.json` | `a6a6d5663804f40845eea37326f60109d25affacdd6973fe23a226998a1dba9f` |
| Number comparison `/tmp/foundation-v2583-number-comparison.json` | `de4f5d14881a1fa2e15302e38fa5f52496a33817340f5eb7fed5cb43f9990966` |

Independent read-only review: `/tmp/foundation-owner-pe-review-v2580/REVIEW.md`, including its V2583/V2585 update. These absolute paths identify retained local evidence; the source-only archive above retains the selected source and receipts with their provenance maps. This documentation author executed no build, test, managed verifier or Git operation.

Later local evidence: `/tmp/foundation-v2669-feed`, `/tmp/foundation-v2675-consumers`, `/tmp/foundation-v2688-graph-gate/receipt.json`, `/tmp/foundation-v2671-inspector.cobertura.xml` and `/tmp/foundation-v2682-coverage-gate.log`. Compatibility source proposal: `/tmp/foundation-compat-dependency-v2657`. These are original evidence locations; use the public archive and its maps for the retained source-only selection.

## Completed final managed gates

The actual routing record is `/tmp/foundation-actual-commands-v2748.md`. Its executed routes supersede the unexecuted V2620 orchestration proposal. The accepted inspector is the actual-source split V2644; its manifest and V2682 coverage gate accept 122/122 lines and 118/118 branches. The copied, unused CoverageGate parser in the split directory is historical source, not the executed gate. Original recursive DLL/PDB inventories were restored and verified after coverage measurement.

| Gate | Actual result and limits |
| --- | --- |
| Final compile/graph V2705/V2715 | PASS: 16 positive consumer cases and four expected canonical-only PF negatives; exact eight-ID common-version package graph |
| Runtime V2715 | PASS: all 16 CanonicalOnly, LegacyOnly, FacadeOnly and CompatibilityOnly consumers across .NET 8–11, with recursive pre-run and verified post-run identities. Corrected V2695 consumers exercise all three actual legacy PresentationFramework forwarding routes |
| Package legacy actor V2716 / replay V2718 | PASS: unchanged genuine-reference caller, 80/80. Eight baseline and two supplemental DLL hashes match original V2579 actor exactly |
| SDK V2698/V2690/V2700 | PASS: genuine ninth SDK package, published compiler and extracted installed SDK; all 16 source/installed evaluations, normal Version, CPM VersionOverride and WindowsWpf exclusions. These are evaluations, not all-profile application builds |
| Full selected published DLL origin V2744 | PASS: 492 published DLLs, comprising 476 package DLLs (including 312 satellites) and 16 consumer DLLs, across 156 package instances. Exact first-party feed ZIP comparisons: 96; third-party archive checks: 60; sealed physical input files: 735 |
| Original-source WindowsBase regression V2719/V2724 | PASS: 759/759 actual tests |
| Earlier main-reconciled producer V2734 / Compatibility V2735 | PASS: strict integration build, zero warnings/errors, 127.54 seconds. Separate from original V2579/V2669 and later live-main installation |
| Earlier main-reconciled actor/PDB V2745 | PASS: six DLL/PDB pairs and 1,168 source documents verified against its pinned integration source; actor directory `/tmp/recovery-v2745-actor` |
| Earlier main-reconciled unchanged caller V2746 | PASS: 80/80 with original caller hash and MVID; receipt `/tmp/foundation-v2746-current-legacy-replay.json` |

The V2744 package provenance gate independently checks physical ZIP SHA-512 and sidecars versus NuGet content hashes and lock files. Its reviewed V2738 helper uses the actual NuGet API for signed archive content hashing; these algorithms are distinct and are not interchanged. Every selected managed runtime/resource DLL must map to verified package/archive bytes or the identified consumer output. RID/native assets are excluded by an explicit fail-closed profile. This is full selected managed-DLL provenance, not native release acceptance.

The earlier V2694 invented-route runtime failure remains historical failed evidence; it is replaced for acceptance by the corrected real routes and passing V2715 runs. The earlier V2639/V2641 empty helper-coverage runs and initial V2671 parser failure also remain retained failures, with acceptance supplied only by the actual split/report and repaired V2682 gate.

All absolute paths here identify original root-retained local evidence. Actual main validation, bounded source/output context binding and mechanical source-only sealing are complete. Fresh independent review V2901 and scoped managed acceptance pass; this record does not assert a package publication or full release.
