# Named colors validation — 18 October 2026

This dated record covers the corrected `System.Windows.Media.Colors` declaration and 141 named values on the frozen recovery-v2274 actor. The [consumer guide](../../named-colors.md) describes the contract; [validation sources](../../../validation/ColorsApiParityV2274/README.md) retain the source-only fixture, official-reference caller and scope helper. Independent archive extraction and acceptance review are required before publication; this record does not assert that review has completed.

The two product-source changes are `src/RPF.PresentationCore/Colors.cs` and `schema/named-colors.cs.template`. Together they declare a public sealed class; Colors.cs supplies its private parameterless constructor. All 141 public static read-only Color properties and their byte-origin construction remain unchanged. The unchanged schema provenance is v10.0.12; its 141 outputs match the genuine v10.0.13 values without relabeling that older source catalog.

## Executed gates

| Gate | Recorded result |
| --- | --- |
| Strict builds | Product: zero warnings/errors, 73.91 s (`/tmp/colors-v2274-pf-strict.log`); facade: 5.62 s. Focused fixture: zero warnings/errors, 3 s (`/tmp/colors-v2279-focused-build.log`). |
| Actual-product fixture | Plain run passed 2/2; covered behavior run passed 1/1; separate post-restoration closure guard passed 1/1. No skips or TODO outcomes. Literal values cover every getter, including Transparent and aliases; the fixture also checks class shape and activation rejection. Private-constructor invocation measures implementation coverage, not a consumer API. |
| Complete public Colors metadata | Raw comparison passed against genuine WPF runtime metadata: 141 getters, 141 properties and zero public constructors. All 5,926 leaf and 2,972 cardinality mutations were rejected. `/tmp/colors-v2278-metadata/full-comparison.json` records the comparison; `/tmp/color-converter-v2232-runtime-metadata/Colors.json` is the genuine oracle. Private-constructor source shape is separately verified; no complete private ABI match is claimed. |
| Genuine-reference consumer | Caller compiled against four genuine SDK reference assemblies, zero warnings/errors in 2.56 s. The frozen caller passed all 148 checks on the pinned RPF actor: 141 direct getters and seven class-shape, generic-use and copy checks. Host build: zero warnings/errors in 2.46 s. This is genuine-reference compilation and portable replay, not Windows WPF runtime execution. |
| Physical closure controls | All 15 copied controls rejected for the intended reasons: eight missing-input, six manifest and one truncated-root cases. The inspected root and supplied manifests participate in the checks. |
| Coverage | 143/143 reported executable source lines covered (100%): six in Colors.cs and 137 in generated WpfEventApi.g.cs. Branches are 0/0, percentage **null / N/A**, not 100%. The 142-method scope comprises all 141 getters and the private constructor. |
| Restoration | All 135 recursively backed-up binaries restored byte-for-byte; post-restoration hashes, caller replay and actor receipts agree. |

The frozen caller is `ColorsOfficialCallerV2277.dll`, SHA-256 `b495c96f46f2a837bf9eb09dfc97f6d799f621ff4da96a70357b47457e100ef6`. Replay is recorded in `/tmp/colors-caller-v2278/receipts/replay.json`; copied-control logs are `/tmp/colors-v2279-closure-controls*.log`. The driver was retained byte-for-byte from the accepted converter driver, with context, scope and host sources retained separately.

## Actor and coverage provenance

`/tmp/recovery-v2274-actor`, `/tmp/recovery-v2274-sources` and `/tmp/recovery-v2274-results` form the final cohort. Source proof records 1,147 PDB document records, 1,142 unique sources, six DLL/PDB pairs, ten root DLLs, 26 satellites and eight pins; every recorded source-proof result is true. These counts describe the audited closure, not additional Colors APIs.

`/tmp/colors-v2279.cobertura.xml` is the raw measured report; `/tmp/colors-v2281-coverage-receipt.json` records its 143/143 lines and 0/0 branches. The scope receipt `/tmp/colors-v2281-scope/receipt.json` has `scopeValidated: true` and `coverageMeasured: false`: it validates selection, while the coverage receipt measures execution. The actual producer paths are `src/RPF.PresentationCore/Colors.cs` and `src/RPF.PresentationCore/obj/Release/net10.0/WpfEventApi.g.cs`. The complete selected methods were audited using PE IL and PDB sequence points, including hidden points; this is not a claim that line coverage measures every IL instruction.

The retained scope helper is `/tmp/colors-scope-v2276/Program.cs`, with object-shaped `{start,end}` ranges. Its strict build passed with zero warnings/errors in 3 s (`/tmp/colors-v2281-scope-build.log`). An initial range-format gate failed JSON validation and was fixed only in the emitter; no product or test changes or repeated test runs followed. A separate failed v2280 build used a BaseIntermediateOutputPath override and produced eight duplicate-attribute errors; the successful helper build used default outputs. These diagnostic corrections do not change the measured actor or coverage run.

## Boundaries

The cohort establishes the public Colors declaration and named-value contract. It adds no brush, rendering, animation, ICC/profile/native-state, complete Color or whole-WPF parity. Reflection-based construction is a fixture mechanism only. The [Color value-core](../color-value-core-2026-10-18/README.md), [numeric API](../color-numeric-api-2026-10-18/README.md) and [ColorConverter](../color-converter-2026-10-18/README.md) dossiers remain unchanged; their Colors gaps describe those historical cohorts and are superseded for this bounded class contract by the evidence above.
