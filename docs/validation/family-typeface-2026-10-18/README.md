# FamilyTypeface validation — 18 October 2026

**Actual frozen-cohort validation, final main-project build/tests, source-only sealing and independent extraction review PASS.** The [consumer guide](../../family-typeface.md) describes the public face owner and its real device-font dictionary. Metadata, replay and coverage below bind the final product sources from `/tmp/rpf-family-v2702` and frozen `/tmp/recovery-v2730-actor`. A separate fresh build and 14-test run validate the installed main sources.

## Scope and measured cohort

One new public type contributes 38 declaration rows: one public constructor, three ordinary methods, 12 properties and 22 accessors. `System.Windows.Media.FamilyTypeface` is unsealed and derives from `Object`. Five new product C# files comprise the class, resource accessor, `FontDifferentiator`, `IDeviceFont` and `ITypefaceMetrics`; 14 resource files contain two keys each (28 values). Public construction lazily obtains the existing real `CharacterMetricsDictionary` through its internal constructor; no public dictionary constructor or factory is added.

The final product cohort incorporates the v2714 field/implicit-constructor style overlay. The accessor and `ITypefaceMetrics` remain as in v2680. The actor freeze retains 1,173 PDB documents, six DLL/PDB pairs, ten root DLLs, 26 satellites and four dependency files. Its candidate manifest binds eight baseline actors plus two supplemental dependencies; the outer actor manifest has 44 entries. The actor's source context was main `77ea` plus accepted Dictionary sources, before the `30e4` commit; those labels describe source context rather than a single committed actor revision. Its foundation owner graph matches the later main public API, but the actor does not represent a rebuild against the later canonical foundation implementation. The separate main build described below uses the installed five C# files, 14 resource files, final test source and unsafe-code project setting.

| Final product file | SHA-256 |
| --- | --- |
| `FamilyTypeface.cs` | `c42d96029e0802d85aeadfa600b3655bd7bdcfa7972fc71b63658165f7b228d4` |
| `FamilyTypefaceResources.cs` | `efae38e337c9656a2d1f3587468c1a5e1c64c45bcf58d2b27046d1679998d9f2` |
| `FontDifferentiator.cs` | `b3f98233d328278650052cc02154fbadce05fcd2f65cfe11bc1c32dc15075d42` |
| `IDeviceFont.cs` | `63cba97bc7f0cfb597ff8b59d9b609e47bbe58eb021ed0a36a8cbe792fe52ef8` |
| `ITypefaceMetrics.cs` | `1365f7c25dcaa626d4a01b6be07bf6fd3d65e1d9cffe19e68b6af1cdce2d8e37` |

## Actual gates

| Gate | Result and retained working receipt |
| --- | --- |
| Strict product compilation | PASS, zero warnings/errors, 89.07 seconds; `/tmp/family-v2724-strict-build` |
| Exact raw runtime metadata | PASS; all 38 declaration rows, both internal interfaces and seven implicit `Virtual|Final|NewSlot` getters; no attribute/nullability normalization. Rejected 1,175 leaf and 552 cardinality mutations; `/tmp/family-v2733-metadata/comparison.json` |
| Plain actual-product fixture | PASS, 15 tests (14 behavior plus one closure), 620 ms; `/tmp/family-v2739-results` |
| Strict genuine-reference caller and host compilation | PASS, zero warnings/errors against official pinned WindowsDesktop 10.0.13 references; `/tmp/family-v2764-strict-genuine-build` and `/tmp/family-v2764-strict-host-build`, source `/tmp/family-caller-strict-v2759` |
| Frozen public-owner caller replay | PASS, 158 explicit checks from the strict caller; `/tmp/family-v2769-strict-sdk-replay.json` |
| Caller and actor controls | Positive cases PASS; six caller/pin negatives and 15 actor/manifest negatives rejected with exact expected exception types and no success JSON; `/tmp/family-v2769-caller-controls` and `/tmp/family-v2769-closure-controls` |
| Whole new executable-file coverage | PASS, 105/105 lines and 44/44 branches (100%) across all three whole files, no source-range exclusions; `/tmp/family-v2742-coverage-receipt.json`, report `/tmp/family-v2742.cobertura.xml` |
| Declaration-only coverage disposition | `IDeviceFont.cs` and `ITypefaceMetrics.cs`: no executable bodies, line/branch coverage N/A; `/tmp/family-actual-fixture-v2712/non-executable-declarations.json` |
| Resource data | `/tmp/family-v2771-resource-receipt.json` binds 14 compiled assemblies and 14 resource data files containing 28 values. Actual-product tests exercise both keys in neutral and all 13 translations, comparing messages with loaded resource sets under French formatting, plus an independent French fallback literal. v2673 source review checked all 28 values against canonical source/XLF; translated exact-text independence is a source-review check, not 28 test-owned literals. Resource data has no executable coverage denominator |
| Post-coverage restoration | All 159 original fixture DLL/PDB files restored; separately rerun closure test PASS; `/tmp/family-v2742-restored-results`, `/tmp/family-v2742-restored.log` |
| Final test source in producer checkout | PASS, zero warnings/errors, 74.38 seconds; `/tmp/family-v2756-main-tests-build`. The v2753 final style changes preserve all 14 tests; `/tmp/family-v2760-main-tests` records 14 PASS |
| Fresh installed main build and tests | PASS, zero warnings/errors, 70.41 seconds after integrating gradient commit 3acf635b; `/tmp/family-v2796-main-gradient-integration-build`, output `/tmp/family-main-artifacts-v2772`. `/tmp/family-v2799-main-gradient-integration-tests` records 14 PASS in 423 ms, none failed/skipped, against that fresh main output |
| Other target frameworks / installed-package consumers | PENDING; no acceptance established |
| Durable source-only archive, inventory/seal and independent extraction review | PASS; archive v2802 and independent v2806 review, identified below |

The measured behavior covers defaults/derivation, signed and strictly positive setters, atomic failures, boundaries/NaN/signed zero, adjusted-name combinations/culture/freshness, differentiator-only equality/hash, dictionary allocation/identity, localized diagnostics, retained runtime interfaces and the real pointer-based advance loop. Source-only v2673 review passed the earlier v2658 implementation; v2710 caller review passed after the strict controls repair. Independent actual-source review v2755 found no blocking product/API or coverage-integrity issue and retained reviewed-input hashes. Its observation of the old caller's warning was resolved by the separate strict caller build above. Source reviews do not substitute for execution receipts.

The caller directly uses `new FamilyTypeface()` and `DeviceFontCharacterMetrics`, with no reflection or internal-constructor bridge in consumer code. Its strict frozen DLL SHA-256 is `4acb63adbcd4f58ac63fce1107727efe2ce8bee932ec1a6ad5d1807a88baac32`, MVID `9282a445-7637-4c80-91a3-e14ef00a88fc`. The replay binds physical actor identities before and after dispatch. PresentationCore SHA-256 is `2caa059ae4a2e57d44e011a001e444cd7dde25d4f03e3165866d070ab3e9a34e`, MVID `9408ec40-24af-4b7c-a979-9cbefd6d7692`.

The final installed main test source SHA-256 is `ad256fa810d3db7231c38868f26ae34fdc498d5044b8c565be64a25cfa024041`. The coverage fixture retains its separately measured nullable-flow helper variant, SHA-256 `e64964aee85d4bf59febbaea6b01a7d4e7384345ba946c9ca1e495b191c1dc09`; whole-file coverage is bound to that fixture, not silently reassigned to the style-adjusted main test source.

Historical attempts remain distinct: v2750 failed with 11 test-only diagnostics before the final style repair. The earlier v2725 genuine caller compiled with one CS8602 warning; its frozen hash `158268d86cc22b379ed2523baf64cedbb9b058ccc5e08795cb116b85f3edfe18` belongs to the earlier replay, not the strict caller. The initial v2772 main build failed with MSB4062 at the custom `UsingTask` bootstrap path when `UseArtifactsOutput` relocated outputs. An ordinary default-output owner bootstrap passed in `/tmp/family-v2774-main-owner-bootstrap`, after which the fresh main build above passed. That preparation does not establish that the separate task-path defect is fixed; its repair is tracked separately.

The first v2740 negative-control attempt failed while editing a read-only copied manifest and is historical failure, not a passed control. The v2722 repair makes only copied files writable before mutation; v2741 first passed those controls, and v2769 passes them with the strict frozen caller. Expected abnormal exits from negative cases are deliberate rejections. Coverage was measured separately from the caller and controls; public replay alone establishes no internal-loop coverage.

The inaccessible `FamilyTypeface(Typeface)` copy constructor, `_readOnly` and `VerifyChangeable` remain excluded: current `Typeface` lacks six required metrics, and no public/retained-interface path creates read-only faces. This scope supplies no full private ABI parity, `FamilyTypefaceCollection`, font discovery/loading, native font engine, shaping, layout, rendering or formatter integration. Future read-only producers require real metrics and restoration of that constructor/guard. These Linux net10.0 actual-RPF results and source-derived expectations do not establish genuine Windows WPF runtime behavior.

The source-only archive and postseal acceptance below close durable retention, inventory/seal and independent extraction review. Working paths identify the original physical inputs and execution receipts.

## Provenance

Authority is dotnet/wpf v10.0.13, commit [`4726a1a94599e1c2aa090f5326e2ca930f016c7d`](https://github.com/dotnet/wpf/tree/4726a1a94599e1c2aa090f5326e2ca930f016c7d). v2651 retains source directly extracted from the pinned archive, neutral Strings.resx, 13 original XLF catalogs and MIT license; v2658 retains the relevant originals. Derived files retain licensing headers. Detailed source pins remain in v2651's `SOURCE-SHA256SUMS`.

| Retained input | SHA-256 |
| --- | --- |
| Canonical source archive | `468c6d66698d00c1e7fbb42c777cfb3c2f6d9af59c4742a4c6fe6ea4d151ecac` |
| Original FamilyTypeface.cs | `d58eededc6eb8c56d9c1ea715305bd20e1e4822c81e971cae4dd61b0937f52fc` |
| Original FontDifferentiator.cs | `784115716485037cc54c3f63ff85b7d0c5275a802d3ba57cab08b02ed9db477d` |
| Original IDeviceFont.cs | `9f822ef44063c3d8ed14ef73b465b0b9d66c2fca47429c9066e14961bf148a47` |
| Original ITypefaceMetrics.cs | `234dcff193b116d2681c0c291d3b7c092725cbf3065147c7c99759f6549ca9b8` |
| Original CompositeFontParser.cs | `e0d67fc3d0593f6d15075935447626756ccff46ba1a7e7831df34ebd56c296ff` |
| WPF MIT license | `ae48df11a335dc1a615f4f938b69cba73bcf4485c4f97af49b38efb0f216353b` |
| Genuine reference metadata JSON, v2662 | `d468da13303eefefe9bd8deb4313dbb28e1f9026ab25baa170ff341d689d11f3` |
| Genuine runtime metadata JSON, v2662 | `2cb45b2066f8db8f9c1b38ca2c395a12b44f465c6752d1b6034ee631b76f817d` |
| Existing dictionary dependency C# | `5fb8fa831c13380163abd718e551ca864151af1b6b2c433f8ad1c66961ebee14` |

The genuine reference PresentationCore input SHA-256 is `bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5`, MVID `bdcaeba9-f472-4daf-93fa-96278e75bfdb`. The genuine runtime input SHA-256 is `0e605ccc78d7929eb8da4473cdcb6d7ef79db07b3f69e780745ae1f2aa5a6e31`, MVID `6cb5dedb-eea3-4832-9a08-c0225e9ff82f`. These identify the input assemblies, not an executed Microsoft runtime oracle or candidate identity.

Dictionary and CharacterMetrics historical validation records retain their own frozen scope.

## Durable acceptance

The [published source-only archive](../../../validation/FamilyTypefaceParityV2730/records/evidence.tar.gz) has SHA-256 `9fee79c472c527050853d409773c1fc8bf2642d11bb12ff90b0ef15b660011ce` (3,137,880 bytes). It retains 1,718 files, 1,717 payload hashes, 1,711 physical-input rows and 45 omitted binary identities. [Independent review v2806](../../../validation/FamilyTypefaceParityV2730/records/independent-review-v2806/REVIEW.txt) passed source, inventory, extraction and evidence checks, including all 1,173 PDB documents and 22 current-main file comparisons.

The separate [postseal acceptance](../../../validation/FamilyTypefaceParityV2730/acceptance.json) supersedes the pending archival/sealing/extraction wording in the archive's preserved preseal document snapshot. The sealed payload is unchanged. All native, Windows-runtime, framework, package-consumer and full-parity boundaries above remain in force.
