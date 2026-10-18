# FontFamilyMap validation — 18 October 2026

**Measured portable build, test, metadata, caller and whole-file coverage gates PASS within the boundaries below. All 26 caller negative controls PASS. Actual-main build/tests and bounded root source/output binding PASS. Replacement archive acceptance is `PASS (independent review V2955)`.** The [consumer guide](../../font-family-map.md) describes the standalone public map. This postseal record supersedes the immutable preseal pending documentation snapshot; the replacement seal and independent review V2955 now pass.

## Candidate and evidence identity

The actual canonical eight-actor closure is `/tmp/recovery-v2860-actor`; replay binds its manifest SHA-256 `e6d33c03e3abaa12651a372017091c0e4d64d81b19072ecd9e16ff5531729957`. Its `PresentationCore.dll` SHA-256 is `30a420a1e12636f70c8524c082bf75b5087cb555eb0fecaf83f86652dbcecdc4`, MVID `f7828e51-840a-4dfe-bd99-d5ed07d4111b`; `WindowsBase.dll` SHA-256 is `e103454bb4d7927602d13aeede350b53c7da89237a69a226dd36b6748dbdb01b`. The actor manifest contains 42 payload rows: 10 DLLs, six PDBs and 26 satellite files; three manifest files bring the retained actor directory total to 45 files. Six DLL/PDB pairs and 1,181 PDB source records are retained. The retained identity receipt is `/tmp/recovery-v2860-results/pdb-review/identity-receipt.json`. These candidate identities supersede the earlier v2766 proposal hashes; the old proposal and independent v2776 source review remain historical evidence.

The public type is an unsealed `System.Object` subclass with 13 declared public member rows: one constructor, four properties and eight accessors, without declared interfaces, overrides or ordinary public methods. Two product C# files contain executable code. Fourteen resource files contain three diagnostic keys each (42 values).

## Measured gates and acceptance status

| Gate | Actual result and boundary |
| --- | --- |
| Canonical strict product build, v2849 | PASS, 0 warnings/errors, 171.23 s; `/tmp/font-cohort-v2849-canonical-strict-main-tests-build`; does not establish final installed-main acceptance |
| Isolated canonical map tests, v2855 | 8 PASS, 731 ms; `/tmp/font-cohort-v2855-FontFamilyMap-canonical-tests`; keep separate from focused fixture counts |
| Actual fixture strict build | `/workspace/scratch/font-map-output-v2872/evidence/strict-build.log`: PASS, 0 warnings/errors, 5.89 s |
| Plain actual fixture | `plain.log`: 11 PASS, 513 ms: 10 behavioral tests (159 assertions) plus one actor guard |
| Covered actual fixture | `coverage.log`: 10 behavioral tests PASS, 1.134 s; actor guard excluded during instrumentation |
| Restored guard | `restored-guard.log`: 1 PASS, 348 ms after complete backup/restoration; retained postbuild/restored DLL/PDB/manifest SHA manifests agree |
| Whole-file coverage | `/tmp/font-map-v2887-coverage-gate-result.json`: PASS, 109/109 executable lines and 68/68 branches, both 100%; 98% minimum; both complete executable product files, `ranges: null` |
| Raw candidate metadata | `/tmp/font-canonical-v2873-metadata/FontFamilyMap-compare`: PASS, `rawEqual=true`, 413 rejected leaf and 203 rejected cardinality mutations; attribute-owner blindspot requires supplement below |
| Qualified attribute-owner supplement | v2865 canonical PASS, old v2834 FAIL, 2 attributes / 26 scopes; one-leaf and causal physical-owner negatives reject; bounded independent v2879 review ACCEPT |
| Genuine-reference caller build | v2883 genuine WPF 10.0.13 strict build PASS; only compiler nullability correction was `map!.ToString`; caller frozen in `/tmp/font-map-caller-v2783/frozen` |
| Actual portable caller replay | v2884 host and v2886 replay: 468/468 PASS, actual dispatch executed; `/tmp/font-map-caller-v2783-v2886-result.json` |
| Caller negative controls | PASS v2896: 2 positive receipts and 26 causal negatives, absent negative receipts, 10.405 s; `/tmp/font-map-v2896-controls`; retain the v2893 PermissionDenied copy failure as historical no-result |
| Final main installation and validation | PASS: strict main build `/tmp/font-main-v2913-tests-build`, zero warnings/errors, 82.8695389 s process (82.57 s MSBuild); actual-main map tests `/tmp/font-main-v2917-map-tests`, 8 PASS, 471 ms test (0.8648497 s process). Bounded root source/output context binding PASS (v2911); tests execute actual main `RPF.Presentation.Tests.dll` from `/tmp/family-main-artifacts-v2772/bin/RPF.Presentation.Tests/release_net10.0`. Earlier `/tmp/font-main-v2909-tests-build` timed out after 180.2867229 s (exit 137); this is historical failure evidence, never PASS |
| Replacement durable archive, inventory/seal, extraction review | `PASS (independent review V2955)`; the measured replacement and independent review are recorded below |

The coverage gate selects all executable lines in `FontFamilyMap.cs` (SHA-256 `bd4d4cf0d6d74ca52e357646827228487d90d2fa3fbdf387d7d3899727f84ab7`) and `FontFamilyMapResources.cs` (`2eb64a0a9983b3dd57c6bcb54fd7b0cdc50a1db93ec54231d6c69a111fd1ff37`). Its report SHA-256 is `e2deb52128ac0e6bcc57422e3635ea9e272d23c95a3d3a0e25d3cf9e748e3d4b`. Non-executable lines do not enter denominators; zero branch denominators are N/A. This selected-source gate is distinct from the coverage tool's aggregate percentages across the much larger actor closure, and the caller replay supplies no production coverage measurement.

The fixture retains complete `precoverage-closure.tar.gz`, its hash, backup/restoration verification and SHA manifests under `/workspace/scratch/font-map-output-v2872/evidence`. Preserve the earlier `plain-wrong-host-v2885.log` failure alongside the successful chain; it supplies no passing fixture evidence. The executed fixture covers Unicode grammar/overflow/failure atomicity, scale boundaries, storage and internal branches, plus 42 independently stated resource values, exact key sets, `de-AT`/`af-ZA` fallback and culture formatting. Independent v2776 source review compared all 42 values with pinned catalogs.

## Actual-main context boundary

Root executed `/tmp/font-main-context-v2911` after the actual-main build/tests. Its source/output attestation checks 52 current-main source/document pins and 17 selected current physical output identities, with test deps/runtimeconfig retained separately as selected context. The 35 installed font files match selected producer bytes; four product C# files also match immutable actor2860 source and its 1,181-source PDB receipt. Eleven main build-context files and the external source-proof target are pinned. This bounded root attestation does not establish complete compiler-input closure, independent current-main managed-PDB provenance, historical runtime hashes or complete runtime/native/satellite closure. Frozen actor2860 remains separate from actual main, and their output hashes need not agree. The pin checks include the six preseal documents, not these postseal replacements. Foundation parent is unsigned `8f232fa28f572a35955a2592c31bad7f17fff6ba`; the two source sections retain this shared verification cohort.

## Metadata ownership boundary

Independent fixture review `/tmp/font-fixture-review-v2895/REVIEW.md` accepts the bounded actual-DLL execution, source binding, restoration and whole-file coverage evidence. Its body inventory accounts for 31 map bodies and 49 collection bodies, with no omitted executable source body. Each fixture restored 160 recursive DLL/PDB/manifest files byte-equal before its final guard passed. Root subsequently retired the expanded fixture binaries into the original `precoverage-closure.tar.gz`; fixture `evidence/RETIREMENT.txt` and `retirement-{backup-check,current-check,tar-compare}.log` retain that transition. These are preserved historical execution results, not a claim that retired binaries remain expanded.

The shared [source-only evidence archive](FONTCOHORT-source-evidence.tar.gz) belongs with this dossier and binds both map and collection evidence. Replacement seal measurements: `3795323` bytes; SHA-256 `493243e935419c59b668a69bd51b30f00d6474282dfcb2ae94c507e54829234b`; `2126` regular files; `2125` payload hash entries; `3738` physical-origin/CAS mappings; 58 external identities actually read and hash-checked. Fresh independent replacement extraction review: `PASS (independent review V2955)`. The [postseal acceptance record](POSTSEAL-ACCEPTANCE.md) and [independent review](independent-review-v2955.md) are root-installed companions; their final identities are recorded in the companion files. The minimal public source packet is `validation/FontFamilyMapParityV2910` at repository root.

The v2936 archive remains immutable historical evidence: 3,770,278 bytes, SHA-256 `485c7ac705d6de8856426cc92d39d9f10c112ab91ffa9b06178ca696cc4bcce6`, 2,089 regular files, 2,088 payload hashes and 3,686 mappings. Independent v2945 review BLOCKED its complete-snapshot retention claim: 49 physical generated-source origins were unmapped, with 46 distinct contents absent from CAS and three duplicates already retained. This did not demonstrate an omitted PDB document or measured product executable body. Root is preparing a new seal retaining all 49 origins under safe numeric logical names. Preserve the failed v2936 bytes and review; do not describe them as accepted complete-snapshot evidence.

The shared archive preserves the immutable preseal pending documentation snapshot. This postseal record and its root acceptance/review companions supersede that snapshot's pending states without changing the original archive bytes. Updating live documentation after sealing does not retroactively change the source/document pin checks recorded for that earlier snapshot.

The accepted FullMetadata raw extractor compares names, signatures, flags, attributes, parameters/returns, modifiers and nullability, but its attribute projection uses FullName/constructor text/argument FullName without defining-assembly identity. Therefore `rawEqual=true` and its mutation totals alone do not prove attribute-owner equality.

The supplemental `/tmp/attribute-owner-gate-v2846` tool qualifies the observed attribute types, constructor declaring types/parameters and decoded enum argument types, retaining 26 scopes and both attribute rows on `Target` and `Unicode`. `/tmp/attribute-owner-v2865-results` records genuine self equality and canonical v2860 equality, rejection of old v2834 with 16 owner-related differences, and rejection of an edited single owner leaf. `/tmp/attribute-owner-v2878-compare-{Reference,Candidate}` independently checks a compiled physical-owner change: self comparison passes and candidate comparison rejects exactly four changed owner leaves while attribute FullName, constructor/string argument and scalar value remain unchanged.

Independent `/tmp/qualified-attribute-review-v2879/REVIEW.md` accepts this bounded remediation. It does not certify arbitrary attribute shapes or every named-member declaration type: the gate retains a named member's declaring type and decoded TypedValue but does not separately encode its FieldInfo.FieldType/PropertyInfo.PropertyType identity. This supplement retains, rather than replaces, FullMetadata and member-owner checks. No whole-public-API or full parity claim follows.

Preserve failed/retry evidence: v2874 owner-reference build failed NETSDK1005; v2876 candidate extraction failed because PresentationFramework was absent. Corrected copied-project builds and completed-closure extraction supply the successful v2876/v2878 physical control. The collection retains its own separately bounded one-attribute supplement; this map review does not certify that separate gate.

## Frozen caller and platform boundary

The genuine-SDK-compiled caller SHA-256 is `044648fdf3752614b77fcc41207ca04f678e8a51a606f14da77b2ad39a7067e0`, MVID `d3aed152-121d-4ce4-b17b-a5ac66178707`; its manifest SHA-256 is `69d711de43021d128180124bf189a355dcef92687258d16c7e3dfa1c4ee1e193`. v2886 records `guardOnly=false`, `dispatchExecuted=true` and actual construction/ordinary public derivation through this frozen caller against the canonical actor closure. The 468 checks are bounded source-derived public expectations executed on portable RPF. Genuine Microsoft assembly metadata and genuine SDK compilation do not constitute genuine Microsoft Windows WPF runtime observations. Caller replay does not establish localized satellite closure, native font behavior or coverage.

## Public contract and integration boundary

The genuine contract includes `Public, BeforeFieldInit`, a public parameterless constructor, nonvirtual public accessors and setter parameter name `value`. `Unicode` and `Target` carry `DesignerSerializationOptionsAttribute(SerializeAsAttribute)` with no named arguments; the supplement checks the observed WindowsBase owner. The reference signatures retain canonical nullable-oblivious metadata. Public null storage/exception behavior is documented separately from metadata nullability.

Target helper accessors preserve the accessor metadata contract. Retained internals include the five-argument constructor, shared range array, mutable `Default` instance, parser, simple-map test, membership and nonsealed `Range`. Only unused internal `MatchLanguage` and `MatchCulture` are omitted because current `XmlLanguage` lacks genuine `RangeIncludes`. The public Language setter retains the canonical two assignments and final `XmlLanguage.Empty` reference. Future composite-font integration needs the genuine dependency and omitted methods. No full private ABI parity is claimed.

Public construction and storage require no owner or native stack. Assigning Target does not discover or load fonts. `FontFamily`, `FontFamilyMapCollection`, composite-font ownership, public fallback selection, font resolution, native discovery/loading, measurement, shaping, layout, rendering and formatter integration remain outside scope. Existing foundation slices retain their own acceptance boundaries.

## Provenance

Authority is dotnet/wpf v10.0.13, immutable commit [`4726a1a94599e1c2aa090f5326e2ca930f016c7d`](https://github.com/dotnet/wpf/tree/4726a1a94599e1c2aa090f5326e2ca930f016c7d). Original `FamilyMap.cs`, `CompositeFontParser.cs`, `XmlLanguage.cs`, neutral `Strings.resx`, 13 original XLF catalogs and the full MIT license were extracted unmodified from the pinned archive. Derived product files retain license attribution. The research `SOURCE-SHA256SUMS` pins all originals and selected declaration evidence.

| Retained input | SHA-256 |
| --- | --- |
| Canonical source archive | `468c6d66698d00c1e7fbb42c777cfb3c2f6d9af59c4742a4c6fe6ea4d151ecac` |
| Release HTML linking v10.0.13 to commit | `33507a6df528ee69bffa699d1a29ca71609b0a3b43c37cd9927fa63d5a0f41b0` |
| Original `FamilyMap.cs` | `c0f58e6469079760987ef21e9970ad9e68d7425328f1e9642d0e0763c9bf33d9` |
| Original `CompositeFontParser.cs` | `e0d67fc3d0593f6d15075935447626756ccff46ba1a7e7831df34ebd56c296ff` |
| Original `XmlLanguage.cs` | `5d10f9406259e8eccc97cba8a3f7a260fa1bf9192a6ca620d7f42bdaf90e6aab` |
| Original neutral `Strings.resx` | `7a72f98b7f098b2a9a5264ece7a6f1506e5376216fa93707319075f9a88122af` |
| WPF MIT license | `ae48df11a335dc1a615f4f938b69cba73bcf4485c4f97af49b38efb0f216353b` |
| Selected declaration JSONL | `cb76531a8511e1d256fac87084f6782d4f38096ac5956a8540b21e9cd0ff25ad` |
| Genuine reference metadata JSON, v2770 | `07677ad536f157b2e98821897fe77f562b2fba3ab24e09d4ff4ddc7aef823c55` |
| Genuine runtime metadata JSON, v2770 | `d7e35b67a5ac4f5ec2d77393b3d54f0c38403f46325f5449a279ade0be2c3b45` |

The genuine JSON captures provide assembly metadata evidence, not Microsoft runtime execution. Neither they nor the declaration inventory alone establish candidate identity or functional acceptance. The measured receipts above supply bounded portable evidence; replacement archive measurements and independent review V2955 pass.
