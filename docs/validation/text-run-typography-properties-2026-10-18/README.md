# TextRunTypographyProperties validation — 18 October 2026

The [consumer guide](../../text-run-typography-properties.md) describes the bounded typography contract integrated from the v2466 source replacements. Strict compilation across .NET 8–11, net10.0 actual-product behavior, exact raw public/protected metadata comparison, 107-check genuine-reference consumer replay, whole new-file executable coverage and integrated main-project tests **PASS**. These results establish this contract and its bounded internal representation; they do not establish a text engine or Windows WPF runtime parity. Source-only archive integrity and independent extraction review are separate records.

## Bounded contract

The public type is `System.Windows.Media.TextFormatting.TextRunTypographyProperties`: abstract, unsealed, derived directly from `System.Object`, with no declared interfaces or custom type attributes. Its entire public/protected contract comprises 43 abstract getter-only properties, an implicit protected parameterless constructor and protected nonvirtual `void OnPropertiesChanged()`. The properties consist of 32 Boolean, four Int32 and seven existing font-enum getters. The declaration inventory is 88 rows: 43 properties, 44 methods and one constructor, including accessor rows. There are no declared `Equals`, `GetHashCode` or equality-operator overrides. Final public metadata passes exact raw comparison, including attributes, parameter metadata, nullability and accessor declarations, without normalization.

Canonical source retains a private nullable feature-array field and internal typed `DWriteFontFeature[] CachedFeatureSet` accessor. Get/set preserve reference identity; the field starts null and the protected hook unconditionally clears it. Neither construction nor cache operations evaluate abstract getters. The base class does not validate or normalize derived getter values. Object identity equality and hashing remain inherited; verification must not assume fixed hashes or absence of collisions.

The complete internal representation scope also includes `MS.Internal.Text.TextInterface.DWriteFontFeature` and `DWriteFontFeatureTag`, with all 79 named Int32 constants. Genuine and actual-candidate metadata establish an internal sequential struct, exactly two mutable public instance fields in order (`nameTag` of the tag enum, then UInt32 `parameter`), and one public two-argument constructor. Default metadata size and packing are zero. The primary struct constructor introduces no capture fields or extra methods. Actual-product tests verify size 8 and offsets 0/4, constructor values, defaults and value copies. These are candidate observations, not Windows execution observations.

These private types are defined in PresentationCore here instead of genuine DirectWriteForwarder. The C# tag enum omits the genuine C++/CLI enum's `BeforeFieldInit` flag. The bounded adaptation preserves numeric and storage representation; it does not claim exact private assembly ownership or byte-identical private metadata. The final DLL/MVID/source/PDB-bound proof establishes 79 ordered literal constants equal to the genuine raw constant records, 80 total fields including `value__`, Int32 storage and zero methods/initializers. Resolved struct field/constructor/layout records and parameter metadata also compare equal. Raw metadata tokens and signature blobs are retained separately and are not equated.

| New production file | Adopted source SHA-256 |
| --- | --- |
| `src/RPF.PresentationCore/TextRunTypographyProperties.cs` | `7cbd0c8e3618649b6817fc7f1cc07d81ea2613422e4c42c91341a48fafb7a47b` |
| `src/RPF.PresentationCore/Interop/DWriteFontFeature.cs` | `a52a4b033ab75d9d659d1cea91f776e04f16125bae1926b3bf66a642aae51f8e` |
| `src/RPF.PresentationCore/Interop/DWriteFontFeatureTag.cs` | `7e3ddef75ce0f96a86fd7dab0339b456e87752108d92f316f6cc2d6ffd141007` |

The source-only independent review is `/tmp/typography-review-v2489/REPORT.md`. It confirms the declaration counts and source behavior, and identifies fixture-refresh obligations. It is not execution or coverage proof. Seven narrow conditional analyzer suppressions preserve canonical mutable fields, spelling, native enum order, identity behavior and typed cache replacement without adding public API.

The scope establishes no font-feature production, shaping, text measurement, layout, rendering, native DirectWrite bridge or complete formatter. The cache representation alone does not establish a consumer. `TextRunProperties` and its remaining dependencies are not completed by this addition. The portable RPF replay and genuine metadata inspection are distinct from genuine Windows WPF execution.

## Executed gates and original evidence inventory

| Gate | Status | Required evidence |
| --- | --- | --- |
| Genuine internal metadata extraction and contract decision | Retained oracle inspected | Official runtime assembly identity, input hash and extraction record below; bounded ownership/enum-flag adaptation stated above |
| Strict net10.0 actual-product build, including PresentationCore, facade and PresentationFramework | PASS; exit 0, no timeout, zero warnings/errors; build-reported 123.64 s, process elapsed 123.922 s | `/tmp/typography-v2497-strict-bounded/receipt.json`, `stdout.log`, `stderr.log` |
| Strict PresentationCore compile-only checks on remaining targets | PASS net8.0, net9.0 and net11.0; each exit 0 without timeout and zero warnings/errors; build-reported 75.67 s, 66.71 s and 33.35 s respectively | `/tmp/typography-v2519-PC-net8.0`, `/tmp/typography-v2519-PC-net9.0`, `/tmp/typography-v2519-PC-net11.0`, each `receipt.json`, `stdout.log`, `stderr.log` |
| Final actual-DLL fixture build | PASS; zero warnings/errors, 2.63 s | `/tmp/typography-v2507-fixture-build/receipt.json`, `stdout.log`, `stderr.log`; fixture `/tmp/typography-fixture-v2498` |
| Plain actual-product fixture | PASS; 8 passed, 0 failed/skipped; reported 447 ms | `/tmp/typography-v2509-plain/receipt.json`, `stdout.log`, `stderr.log` |
| Exact public/protected metadata comparison | PASS exact raw equality; 1,837 leaf and 925 cardinality mutations rejected | `/tmp/typography-v2506-metadata/TextRunTypographyProperties.json`; `/tmp/typography-v2506-metadata-compare/receipt.json`, `stdout.log`, `stderr.log` |
| Actual internal PE shape | PASS; struct two fields/one constructor, enum 80 fields/79 constants/zero methods | `/tmp/typography-v2506-interop-extract/receipt.json`, `stdout.log`, `stderr.log`; private owner and enum flag differences retained |
| Final enum and resolved representation proof | PASS; all 79 ordered raw constants equal; source/PDB/DLL/MVID bound; struct resolved shape and parameter metadata equal | `/tmp/typography-v2515-enum-proof/receipt.json`; actual PDB SHA-256 `e67a0da0ef4faed53cdd918b9131bd38e68cf937127c3a783f146f54aceae1ba` |
| Frozen genuine-reference consumer replay | PASS; exactly 107 returned checks, `dispatchExecuted=true`, `guardOnly=false`; exit 0 without timeout | `/tmp/typography-v2509-caller/receipt.json`, `stdout.log`, `stderr.log`; `/tmp/typography-v2509-caller-result/replay.json` |
| Covered behavioral fixture | PASS; 7 passed, 0 failed/skipped; reported 958 ms | `/tmp/typography-v2510-covered/receipt.json`, `stdout.log`, `stderr.log` |
| Whole two-file executable coverage | PASS; 5/5 lines (100%); 0/0 branches N/A, percentage null | `/tmp/typography-v2510.cobertura.xml`, `/tmp/typography-v2510-coverage-receipt.json`, `/tmp/typography-v2510-coverage-gate.log` |
| Binary restoration and separate closure fixture | PASS; 159 DLL/PDB files restored with matching hashes; 1 passed, 0 failed/skipped; reported 309 ms | `/tmp/typography-v2510-binaries`, `/tmp/typography-v2510-restored.log`; `/tmp/typography-v2510-restored-closure/receipt.json`, `stdout.log`, `stderr.log` |
| Physical closure controls and post-run integrity | PASS positive guard and 15 intended negative rejections; all 43 actor hashes unchanged | `/tmp/typography-v2511-controls`, `/tmp/typography-v2511-closure-controls`, `/tmp/typography-v2511-actor-after.log` |
| Final strict main-project test build and focused run | PASS; build zero warnings/errors, 67.72 s; 7 passed, 0 failed/skipped, reported 438 ms; both exit 0 without timeout | `/tmp/typography-v2516-main-build` and `/tmp/typography-v2518-main-run`, each `receipt.json`, `stdout.log`, `stderr.log` |

The actual-DLL fixture references eight physical candidate assemblies and compiles no replacement product declarations. Its seven behavior cases exercise all 43 getters, raw/extreme integer and enum returns, and recording/throwing getters. Construction, inherited identity equality/hashing and cache operations do not read getters. Cache cases cover initial null, null assignment, empty/populated array reference identity, aliasing, instance isolation, replacement, repeated clearing and repopulation. Struct cases cover constructor extremes, defaults, mutable fields and boxed/array value copies; reflection and SRM inspect actual product types. The eighth plain case checks physical closure and is excluded from instrumentation, then rerun after restoration.

| Whole selected executable file | Executable lines | Branches |
| --- | --- | --- |
| `TextRunTypographyProperties.cs` | 3/3 (100%) | 0/0, N/A |
| `DWriteFontFeature.cs` | 2/2 (100%) | 0/0, N/A |
| Total | 5/5 (100%) | 0/0, N/A |

The coverage receipt selects both complete files with `ranges=null` and source hashes matching the adopted table. Report SHA-256 is `c3997654438086c946a61860fde64896350d3d7e00189ef532d560465ab370aa`. Both files exceed the 98% line minimum. Zero branch denominators are N/A, not 100%; assembly-wide percentages are outside this gate. The declaration-only enum has no executable denominator; its separate final source/PDB-bound PE proof accounts for all constants and the absence of executable methods/initializers.

The earlier fixture builds v2503 and v2505 failed for a missing Windows namespace import and a CS8602 setter annotation respectively; v2507 is the corrected passing fixture build. The v2508 main-project strict build failed 18 test-style diagnostics; the later style correction passes the v2516 build and v2518 run. Historical failed receipts remain diagnostic evidence. The v2498 executed fixture stays unchanged; later main-project formatting changes do not rewrite the original measured fixture cohort or product sources.

## Public caller and actor binding

The frozen caller is `/tmp/typography-caller-v2397/frozen/TextRunTypographyPropertiesOfficialCallerV2397.dll`, SHA-256 `66b9dbf57e8d73d205ddbfcc793951343473d84fd0741fa1583a250a4c57f8c0`, MVID `5c422d3c-104f-4757-8f72-75a98758e2f6`. It was compiled against genuine WPF references and executes against the RPF actor. Its 107 checks cover public base-typed abstract getter dispatch, protected-member access through a derived consumer, reference identity and bounded public shape. It invokes no internal feature/cache API. Exact metadata, internal representation and candidate cache behavior are separate gates above.

The actor is `/tmp/recovery-v2497-actor`, source snapshot `/tmp/recovery-v2497-sources`, recovery results `/tmp/recovery-v2497-results`. PDB verification covers 1,159 logical source records/1,154 unique sources and six DLL/PDB pairs; the cohort contains ten root DLLs, 26 satellites, eight manifest pins and 43 hash-inventoried actor files. The enum is actual PDB document 435 with the adopted enum source hash above. The original PDB review is `/tmp/recovery-v2497-results/pdb-review/identity-receipt.json` and `pdb-review.log`.

The eight-actor manifest SHA-256 is `c276dfef81e1d3e682d116c42e7ac1dc152ad6a25ce03276740ab0d2fe9ab7ee`. Actual PresentationCore SHA-256 is `394949ba03c64c65827ad9c10f549cf2827cb4d83772a20a71b9285d85976ee2`, MVID `2ef6f69d-12f2-476d-90c5-80d5a59be214`. These identities bind the bounded executed cohort. No installed-package consumer run, genuine Windows WPF execution or text-engine acceptance is claimed here. All four target frameworks compile; runtime, coverage and metadata replay evidence is net10.0. Other PresentationFramework targets are outside the additional compile-only checks.

## Retained source and genuine public metadata

Canonical source is [dotnet/wpf v10.0.13](https://github.com/dotnet/wpf/releases/tag/v10.0.13), commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`. Research pins are retained at `/tmp/typography-section-v2396/sourcepins` and fixture evidence at `/tmp/typography-fixture-v2413/evidence`. `PROVENANCE.txt` and the historical `SHA256SUMS.txt` describe earlier source/public-metadata retention; the historical provenance predates the later private-metadata import. Keep its import receipt and complete fixture inventory with it. This documentation worker performed no fresh retrieval or extraction.

| Retained input | SHA-256 |
| --- | --- |
| [TextRunTypographyProperties.cs](https://raw.githubusercontent.com/dotnet/wpf/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/textformatting/TextRunTypographyProperties.cs) | `87b72b1e610f4767ccaf544ee4c85325a39a5bc06554ffcda83c92da377f0a73` |
| [DWriteFontFeature.h](https://raw.githubusercontent.com/dotnet/wpf/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/DirectWriteForwarder/CPP/DWriteWrapper/DWriteFontFeature.h) | `99ef6c1ad9a92526095375a0bda5a5408688cf893f2d3ed0037132df052af3c8` |
| [DWriteFontFeatureTag.h](https://raw.githubusercontent.com/dotnet/wpf/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/DirectWriteForwarder/CPP/DWriteWrapper/DWriteFontFeatureTag.h) | `c3d6d7c3bb4874a4dec0e76698d5eec8430af5809f2407fffe559ebaade95365` |
| [WPF MIT license](https://raw.githubusercontent.com/dotnet/wpf/4726a1a94599e1c2aa090f5326e2ca930f016c7d/LICENSE.TXT) | `ae48df11a335dc1a615f4f938b69cba73bcf4485c4f97af49b38efb0f216353b` |
| `TextRunTypographyProperties.runtime.metadata.json` | `19164d9c5921d1be78d2c5e50ed20fcc99e6c6e779fac5cd00a3d82f5353d721` |

The unchanged MIT license and .NET Foundation attribution accompany the researched source. Source adaptation must preserve required attribution and retain the source/license references with the eventual validation packet; the evidence files are not product stubs.

The retained public metadata identifies `/tmp/genuine-wpf-runtime-v2169/PresentationCore.dll`, SHA-256 `0e605ccc78d7929eb8da4473cdcb6d7ef79db07b3f69e780745ae1f2aa5a6e31`, MVID `6cb5dedb-eea3-4832-9a08-c0225e9ff82f`, identity `PresentationCore, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35`. It was supplied by prior root work and copied unchanged into these source pins. It establishes the genuine public/protected oracle, not candidate equivalence or Windows behavior.

The later `DWriteFontFeature.runtime.metadata.json` includes both private types and has SHA-256 `b519848e84097b863021a40c0a08a5ba30e2b91d121777e4178928b5a3c613d5`. It identifies `/tmp/directwrite-genuine-v2394/DirectWriteForwarder.dll`, SHA-256 `aec60cd1a89ece8f998dd7029ba9e4fd51211a20db1a6f940b16e5aed39cecd7`, MVID `f8b7bc6b-5085-475f-a77e-0ea72dcb7e40`, assembly version 10.0.0.0. `directwrite-import-receipt.json` records static extraction of the 509,736-byte member `runtimes/win-x64/lib/net10.0/DirectWriteForwarder.dll` from Microsoft.WindowsDesktop.App.Runtime.win-x64 10.0.13 and explicitly records `windowsRuntimeObserved=false`. The receipt binds the package SHA-512 to the prior import record; the metadata is complete for the two requested types. The additional DirectWriteForwarder license is retained unchanged. This is genuine metadata evidence, not a candidate test result or Windows runtime observation.

## Retention status

The reusable public source packet is `validation/TextRunTypographyPropertiesParityV2497`: 37 files with 36 entries in `SOURCE-SHA256SUMS`, whose SHA-256 is `15dac0d724b52940897db7629277d3e74f78d029993d2742f5f08f0a1fd292cf`. It retains final `non-executable-selection.json` with the completed enum proof. Its preparation README is historical; actual executed results and frozen identities are recorded above.

The accompanying source-only archive is `docs/validation/text-run-typography-properties-2026-10-18/evidence.tar.gz`; its adjacent SHA-256 sidecar records the archive hash. This embedded README omits the archive's own hash. The archive retains canonical source/license and genuine metadata provenance; adopted product sources and both executed fixture and final main-test sources; original passing and failed process logs; whole-file coverage and source-bound denominators; untouched raw public metadata comparison and mutation counts; private PE extraction and final enum/struct representation proof; frozen caller source/reference identities and replay; actor/PDB/source inventories; restoration and closure controls; compile-only target receipts; the public source-packet manifest; and these four documents.

Temporary paths above identify original evidence retained by that archive. Microsoft binaries, candidate DLL/PDB backups and frozen executable callers are represented by identities and hash inventories rather than executable payloads. The verification seal and internal inventories bind the retained source and evidence. Exact file sets, hashes, candidate/input/source bindings and extraction acceptance are independent review obligations recorded separately. Both navigation pages preserve the existing NumberSubstitution and project-runtime-identity entries; passing this bounded contract does not change their separate results.
