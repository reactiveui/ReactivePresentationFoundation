# CharacterMetricsDictionary validation — 18 October 2026

**Bounded actual-product and integrated net10.0 gates passed; archive sealing and independent extraction review passed.** The [consumer guide](../../character-metrics-dictionary.md) describes BMP device-font metric storage and canonical collection quirks. Retained receipts establish strict compilation, actual-product tests, exact raw public metadata equality, frozen genuine-reference caller replay and whole two-file executable coverage. Final main-test revision v2670 passed integrated build and execution, including a subsequent build and run after the current-main drawing/build updates. No whole-WPF or Windows execution claim follows from these results.

## Scope and retained inputs

The addition is a sealed `System.Windows.Media.CharacterMetricsDictionary` implementing generic and nongeneric dictionaries, with an internal parameterless constructor and no public construction API. Two product C# files supply the dictionary and localized resource accessor. Fourteen resource files retain eight keys each: 112 non-executable data entries. The existing accepted CharacterMetrics implementation, guide and validation remain unchanged.

The bounded contract preserves BMP sparse storage, surrogate code-unit acceptance, canonical supplementary lookup/removal exceptions after allocation, generic duplicate rejection versus nongeneric overwrite, hexadecimal conversion on nongeneric writes only, differing write-validation order, detached key/value arrays, copy validation/partial-write differences, and live enumeration without a version guard. It adds no public font owner, font discovery or engine integration.

| Input or result | Private retained location |
| --- | --- |
| Original source, provenance and planned tests | `/tmp/character-metrics-dictionary-v2595` |
| Mechanical source overlay and independent source review | `/tmp/dictionary-style-preflight-v2608`; `/tmp/dictionary-source-review-v2607/REVIEW.md` |
| Genuine reference/runtime metadata | `/tmp/character-metrics-dictionary-genuine-v2598` |
| Genuine-reference caller compilation | `/tmp/dictionary-v2625-genuine-build/receipt.json`, `stdout.log` |
| Strict actual-product build | `/tmp/dictionary-v2637-strict/receipt.json`, `stdout.log` |
| Actual candidate actor closure and source/PDB review | `/tmp/recovery-v2647-actor`; `/tmp/recovery-v2647-results` |
| Raw metadata comparison | `/tmp/dictionary-v2648-metadata/candidate.json`, `comparison.json` |
| Plain actual-product test report | `/tmp/dictionary-v2656-plain-results/FocusedTests-linux-net10.0.tunit-report.json` |
| Frozen genuine-reference caller and replay | `/tmp/dictionary-caller-v2609`; `/tmp/dictionary-v2660-sdk-replay/receipt.json`; `/tmp/dictionary-v2660-sdk-replay.json` |
| Instrumented behavior report | `/tmp/dictionary-v2672-covered-results/FocusedTests-linux-net10.0.tunit-report.json` |
| Whole-file coverage gate | `/tmp/dictionary-v2672.cobertura.xml`; `/tmp/dictionary-v2672-coverage-receipt.json` |
| Restored DLL/PDB identity verification | `/tmp/dictionary-v2672-before.sha256`; `/tmp/dictionary-v2672-restored.log` |
| Final main-test revision and integrated build/run | `/tmp/dictionary-test-style-v2670`; `/tmp/dictionary-v2677-main-tests-build/receipt.json`; `/tmp/dictionary-v2686-main-tests/receipt.json` |
| Current-main build timeout and successful incremental retry | `/tmp/dictionary-v2699-current-main-build/receipt.json`; `/tmp/dictionary-v2709-current-main-build/receipt.json` |
| Current-main integrated test report | `/tmp/dictionary-v2717-current-main-tests/receipt.json`; `/tmp/dictionary-v2717-results/RPF.Presentation.Tests-linux-net10.0.tunit-report.json` |
| Restored closure test and closure controls | `/tmp/dictionary-v2679-restored-closure/receipt.json`; `/tmp/dictionary-v2687-controls/`; `/tmp/dictionary-v2687-controls.log` |
| Final resource-data and compiled-assembly bindings | `/tmp/dictionary-v2708-resource-receipt.json`; `/tmp/dictionary-v2708-compiled-resources.sha256`; `/tmp/dictionary-v2708-compiled-resources-verified.log`; `/tmp/dictionary-v2708-source-resources-verified.log` |

Private paths identify working evidence. The immutable archive below retains the final source/test cohorts, inventories and verification receipts, with independent extraction review.

## Gates

| Gate | Actual status and scope |
| --- | --- |
| Pinned source/license and genuine metadata inputs | Retained; independent v2607 source inspection reports SOURCE PASS for v2595 inputs |
| Strict actual-product build | PASS v2637: Release net10.0 PresentationFramework graph, exit 0, 0 warnings, 0 errors, 82.25 seconds |
| Candidate raw public metadata equality | PASS v2648: `rawEqual=true`, all declared public/protected metadata; no attribute or nullability normalization; 703 rejected leaf mutations and 351 rejected cardinality mutations |
| Plain actual-product focused tests | PASS v2656: 13/13, comprising 12 dictionary behavior tests and one closure test; zero failed or skipped, Linux .NET 10.0.13 |
| Genuine-reference caller compilation | PASS v2625: exit 0 with warnings treated as errors; official WindowsDesktop 10.0.13 reference directory supplied explicitly |
| Frozen genuine-reference caller replay | PASS v2660: dispatch executed, exactly 160/160 explicit public/interface checks against the actual v2647 eight-actor closure; guard-only false, exit 0 |
| Neutral and 13 satellite resource loading | PASS within the behavior suite: resource sets loaded without parent fallback, all eight keys exercised across 14 cultures, diagnostic formatting checked with `fr-FR` |
| Instrumented dictionary behavior | PASS v2672: 12/12 behavior tests, zero failed or skipped; the plain-run closure test is not counted in this instrumented behavior run |
| Whole two-file executable coverage | PASS root gate v2672: 226/226 lines and 136/136 branches, both 100%, exceeding both 98% requirements; both files selected without line ranges |
| Post-instrumentation restoration | PASS: recursive DLL/PDB hashes restored to the before-instrumentation inventory; restored closure test v2679 passed 1/1 |
| Closure guard controls | PASS v2687: positive case accepted and all 15 negative cases rejected; exact failure logs inspected |
| Resource/data disposition | PASS v2708: eight keys × 14 resource files = 112 verified values, with hashes binding all 14 compiled assemblies; executable coverage N/A |
| Final integrated main-project checks | PASS v2677/v2686: final v2670 tests compiled with 0 warnings and 0 errors in 110.08 seconds; 12/12 passed in 424 ms |
| Current-main integration after drawing/build updates | PASS v2709/v2717: strict incremental build, 0 warnings and 0 errors, 87.62 seconds; 12/12 tests passed in 471 ms (0.91-second process receipt) |
| Earlier current-main build attempt | FAILED v2699: timed out at the 180-second bound, exit 137; retained separately from the successful incremental retry |
| Other target frameworks and installed-package consumers | PENDING; these net10.0 receipts establish no acceptance for them |
| Source-only archive, seal and independent extraction review | PASS: 1,444 files, 1,443 payload hashes, 1,437 physical origins and 43 omitted binary identities; independent full review and final parent-label delta review |

The plain, instrumented and integrated runs observe the same bounded behavior scope; their totals are not additive. Coverage and the original plain run use `/tmp/dictionary-fixture-v2624/SourceTests/CharacterMetricsDictionaryTests.cs`. The final main-test style revision v2670 retains 12 test methods and 224 assertion sites and now has its own integrated compiler and runtime receipts.

The frozen v2647 actor cohort was built against the earlier `22e0` baseline. Its raw metadata, caller replay, resource and coverage evidence remain bound to that unchanged cohort. The later main updates from `22e0` to `77ea`, containing drawing/build changes, were overlaid into the producer used for the v2709/v2717 integrated checks. Those checks do not establish that the frozen actor was rebuilt against `77ea`.

## Caller and identity boundary

The frozen caller entry point is `Observe(CharacterMetricsDictionary dictionary)`. Its public operations were compiled against genuine WPF 10.0.13 SDK references. The guarded host seals the actual eight-actor closure, resolves the dictionary from that PresentationCore assembly, verifies no public constructor exists and reflects the internal parameterless constructor. It passes that real instance to the caller. The caller adds no reflection or construction API. This validates bounded operations on a supplied instance, without validating FamilyTypeface ownership or normal consumer creation.

The v2660 replay records `passed=true`, `dispatchExecuted=true`, `guardOnly=false` and result/expected count 160. Expectations come from canonical source and genuine metadata; Microsoft Windows runtime execution was not performed.

| Bound artifact | Identity |
| --- | --- |
| Actual PresentationCore SHA-256 | `e0938b7c441aecee9a37850fe570004ca45cd065c98ce06a31115e11f7d21185` |
| Actual PresentationCore MVID | `14faa4b6-fb42-43d2-9509-6dbb1635ab5c` |
| Eight-actor manifest SHA-256 | `c75e6bcdae0a58bd909c2f4bdd82598f7c080710f503a966e44be00aa619af0f` |
| Frozen caller SHA-256 | `87c39175dd1b7912baa34bc19987a23b01579c4a3006521951a0852b6b072ac3` |
| Frozen caller MVID | `f63af89a-8db2-4718-b543-5bac4edf59b1` |
| Frozen caller manifest SHA-256 | `04a324664ad9907325699f2eabaaad626ca8ee0013ecdb67e39ea9f71e03f4e1` |
| Coverage report SHA-256 | `5e5653edb650b66ac04b86d8bdde6e47302ffd8431fc235da16391a186872d38` |
| Covered dictionary source SHA-256 | `5fb8fa831c13380163abd718e551ca864151af1b6b2c433f8ad1c66961ebee14` |
| Covered resource accessor source SHA-256 | `93c628c52ae5943f8639c2d34b5c64d43d793c223e7db1bc02aa8452f496ca6e` |
| Integrated v2670 final main-test source SHA-256 | `f982790caee6b29594f6cc9a0fa42d28c564ffdb624d6b9a0b1dc6d214b9a4d5` |

Coverage combines all reported executable lines and branches across both whole files, including the nested enumerator: dictionary 216/216 lines and 136/136 branches; resource accessor 10/10 lines. The resource accessor has no branch denominator of its own; that denominator is N/A, not a separate branch percentage. The aggregate is scoped to these files, not the broad Cobertura report or the entire product.

## Provenance

Canonical source is dotnet/wpf v10.0.13, commit [`4726a1a94599e1c2aa090f5326e2ca930f016c7d`](https://github.com/dotnet/wpf/tree/4726a1a94599e1c2aa090f5326e2ca930f016c7d). The retained source archive SHA-256 is `468c6d66698d00c1e7fbb42c777cfb3c2f6d9af59c4742a4c6fe6ea4d151ecac`. The private proposal retains CharacterMetricsDictionary.cs, FamilyMap.cs, neutral Strings.resx, 13 original satellite XLF inputs and the MIT license. Only the canonical Unicode upper bound and exact hexadecimal parser are adapted from FamilyMap; full FontFamilyMap behavior is outside scope.

| Retained input | SHA-256 |
| --- | --- |
| Original CharacterMetricsDictionary.cs | `849a0f96ee1ebcda45c86c6172b2735fe4d41690b7c1848456bf5436dc078e5c` |
| Original FamilyMap.cs | `c0f58e6469079760987ef21e9970ad9e68d7425328f1e9642d0e0763c9bf33d9` |
| WPF MIT license | `ae48df11a335dc1a615f4f938b69cba73bcf4485c4f97af49b38efb0f216353b` |
| Genuine runtime metadata JSON | `e73cfbb6cb16fd58b7c51d448902c42530efc88f1f0c418e8fb95c25b29d52d1` |
| Genuine reference metadata JSON | `84794439b1b057105e263accf0b8a8285ef1ee1dd7a2da64b5111e4d8ed356fc` |

The proposal's PROVENANCE.txt and manifests retain detailed paths and input bindings. Genuine metadata was supplied by root from WPF 10.0.13; it establishes the input oracle, not candidate equality or Windows runtime execution. The historical failed empty metadata file is not used.

Genuine Windows WPF behavior, owner creation, installed-package consumers, all-framework parity, font-engine integration and full WPF completeness remain outside these claims.

## Immutable evidence closure

The [source-only archive](evidence.tar.gz) is 2,592,678 bytes, SHA-256 `660b0dcdf46a9bcc3383b6cf8c4b7e5dde449392e2d8e1d521152620ef292b69`; its [checksum](evidence.tar.gz.sha256), [historical full review](extraction-review-v2731.md) and [final delta review](extraction-review.md) are retained alongside it. The final delta changes only the parent-signature description and associated sealer/manifests; all 1,440 other files remain byte-identical to the independently reviewed original payload. The external parent has no claimed signature verification; the subsequent root-authored commit is unsigned.

This completion record follows the frozen snapshot. Archived documents and the captured validation source packet truthfully retain their earlier pending-closure wording; this section supersedes that wording. Binary identities, all 1,163 retained PDB source rows, canonical licensed inputs, raw metadata, coverage, restoration, caller controls, integrated checks and historical failures are preserved. The archive redistributes no Microsoft binaries or signing keys.
