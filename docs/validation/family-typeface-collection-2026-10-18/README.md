# FamilyTypefaceCollection validation — 18 October 2026

**Canonical-cohort strict build, actual-product tests, raw metadata comparison, 174-check SDK replay and whole two-file coverage PASS. All sixteen closure controls and eleven caller controls PASS. Actual-main build/tests and bounded root source/output binding PASS. Replacement archive acceptance is `PASS (independent review V2955)`.** The [consumer guide](../../family-typeface-collection.md) describes mutable semantics and the absence of public construction. This postseal record supersedes the immutable preseal pending documentation snapshot; the replacement seal and independent review V2955 now pass.

## Scope and measured cohort

The product supplies `System.Windows.Media.FamilyTypefaceCollection`, its resource helper and 14 resource catalogs: 16 product files, two with executable C#. The focused behavior source has 13 tests and 132 `Assert.That` source sites; assertion-site counts are not a runtime assertion counter.

The sealed class implements six transitive interfaces: generic `IList<FamilyTypeface>`, `ICollection<FamilyTypeface>` and `IEnumerable<FamilyTypeface>`, plus nongeneric `IList`, `ICollection` and `IEnumerable`. Its public surface has 16 member rows excluding the type declaration: nine ordinary methods (`GetEnumerator`, `Add`, `Clear`, `Contains`, `CopyTo`, `Remove`, `IndexOf`, `Insert`, `RemoveAt`), three properties (`Count`, `IsReadOnly`, `Item`) and four accessors. It has no public constructor.

The canonical actor is `/tmp/recovery-v2860-actor`, produced from `/tmp/rpf-font-cohort-v2804` and bound to retained `/tmp/recovery-v2860-sources`. `/tmp/recovery-v2860-results/pdb-review/identity-receipt.json` verifies six DLL/PDB pairs and all 1,181 source documents. The collection is retained as document `sources/000386.source`. This actor incorporates canonical foundation ownership; earlier family/dictionary actor receipts remain scoped to their own historical cohorts.

| Final executable source | SHA-256 |
| --- | --- |
| `FamilyTypefaceCollection.cs` | `2bce05620d1611a46f9211a7845b19c21d488525eca54cd0cc994916b6f1d286` |
| `FamilyTypefaceCollectionResources.cs` | `758fcce4d93eeaa4885d3095dc08b509c560476aa21bf8618cb6ff0ee91fb8ec` |

## Actual gates

| Gate | Result and working evidence |
| --- | --- |
| Canonical producer strict build | PASS, zero warnings/errors, 171.23 seconds wrapper elapsed (167.99 seconds MSBuild); `/tmp/font-cohort-v2849-canonical-strict-main-tests-build` |
| Canonical producer collection tests | PASS, 13 tests, 548 ms, none failed/skipped; `/tmp/font-cohort-v2855-FamilyTypefaceCollection-canonical-tests` and `/tmp/font-cohort-v2855-FamilyTypefaceCollection-canonical-results` |
| Bound focused-fixture strict build | PASS, zero warnings/errors, 6.37 seconds; `/workspace/scratch/collection-output-v2872/evidence/strict-build.log` |
| Plain actual-product fixture | PASS, 14 tests: 13 behavior plus one closure guard, none failed/skipped, 514 ms; `evidence/plain.log` under the fixture output above |
| Raw candidate/runtime metadata | PASS, `rawEqual:true`, 503 leaf and 235 cardinality mutations rejected; `/tmp/font-canonical-v2873-metadata/FamilyTypefaceCollection-compare/stdout.log`, candidate capture alongside it |
| Strict genuine-reference caller and host build | PASS against pinned genuine WindowsDesktop 10.0.13 references; `/tmp/collection-caller-v2784-v2883-genuine-build` and `/tmp/collection-caller-v2784-v2884-host-build` |
| Frozen SDK replay on actual collection | PASS, 174 checks; `/tmp/collection-caller-v2784-v2886-result.json` |
| Fresh caller source review | PASS; `/tmp/collection-caller-review-v2869/REVIEW.txt` |
| Coverage behavior run | PASS, 13 behavior tests, 1 second 133 ms; fixture `evidence/coverage.log` |
| Whole selected executable-file coverage | PASS, 131/131 lines and 46/46 branches, 100%; `/tmp/collection-v2890-coverage-gate-result.json`, report `/workspace/scratch/collection-output-v2872/evidence/coverage/coverage.cobertura.xml` |
| Post-coverage restoration | PASS, all recursively backed-up DLL/PDB files restored byte-equal; fixture `evidence/restored-verification.txt`, matching manifests and `restoration.exitcode`. Separately rerun closure guard: one PASS, 420 ms, `evidence/restored-guard.log` |
| Actor/caller negative controls | PASS: 16 closure cases `/tmp/collection-v2896-closure-controls` and 11 caller cases `/tmp/collection-v2897-caller-controls` |
| Final installed-main build/tests | PASS: strict main build `/tmp/font-main-v2913-tests-build`, zero warnings/errors, 82.8695389 s process (82.57 s MSBuild); actual-main collection tests `/tmp/font-main-v2918-collection-tests`, 13 PASS, 466 ms test (0.7908276 s process). Bounded root source/output context binding PASS (v2911); tests execute actual main `RPF.Presentation.Tests.dll` from `/tmp/family-main-artifacts-v2772/bin/RPF.Presentation.Tests/release_net10.0`. Earlier `/tmp/font-main-v2909-tests-build` timed out after 180.2867229 s (exit 137); this is historical failure evidence, never PASS |
| Replacement durable archive, inventory/seal and independent extraction review | `PASS (independent review V2955)`; shared measurements and final acceptance are recorded with the Map dossier |
| Other target frameworks / installed-package consumers | PENDING |

Root executed main context v2911: 52 source/document pins and 17 selected current physical output identities pass; deps/runtimeconfig are retained separately. The 35 installed font files match selected producer bytes, and four product C# files match immutable actor2860 source/PDB-receipt inputs. This is bounded root source/output attestation, not independent current-main managed-PDB provenance, historical runtime-hash proof or complete compiler-input/runtime/native/satellite closure. Actor2860 remains separate from main. The source/document checks bind the preseal snapshot and do not certify these later postseal bytes. The [Map context boundary](../font-family-map-2026-10-18/README.md) records the shared details.

Raw equality covers the captured declared public/protected contract without attribute/nullability normalization. It includes sealed status, public/protected metadata and implemented interface inventory, member flags, parameter names and captured attributes. FullMetadata filters private explicit-interface methods from its method/accessor rows; behavior fixtures and replay separately exercise explicit operations. `FullMetadata` omits the defining owner of qualified attribute types: equality is not exhaustive attribute-owner closure or a whole-API proof. The mutation counts exercise the captured metadata model only.

The caller is compiled against genuine SDK references without candidate project/source references, then frozen in `/tmp/collection-caller-v2784/frozen`. Its DLL SHA-256 is `d738b0fc42a04a47838ff698d80eefec6d12f933e39caca56421335210bab58d`, MVID `acb7f9a4-4559-498f-85ab-69a20c0ca489`. The host invokes the actual sealed PresentationCore internal parameterless constructor and dispatches `Observe(FamilyTypefaceCollection)` with the resulting mutable collection. The consumer caller uses public/interface operations. This is a real product instance, not a fabricated owner, public factory or replacement collection.

Replay checks physical hashes, identities, locations and load-context membership before and after dispatch for the eight baseline actors plus the frozen caller. PresentationCore SHA-256 is `30a420a1e12636f70c8524c082bf75b5087cb555eb0fecaf83f86652dbcecdc4`, MVID `f7828e51-840a-4dfe-bd99-d5ed07d4111b`. This bounded baseline gate does not certify exhaustive transitive/supplemental dependency or attribute-owner closure. Six malformed-manifest controls target the outer pin comparison rather than the inner parser; the sixteen closure controls pass, including these six bounded outer-pin cases.

Behavior tests and replay cover growth/shifting, identity/order, current equality and first-match removal, duplicate rejection versus duplicate-permitting assignment, null/conversion/index precedence, failed-write atomicity, flags and synchronization root. Copy tests cover rank/type/index/space order, unchecked arithmetic, empty negative-index behavior and direct BCL copying with nonzero lower bounds. Enumeration checks live mutations, invalid/stale Current, Reset, inert Dispose and exhaustion/growth revival. These are Linux net10.0 actual-RPF observations against source-derived expectations, not Microsoft Windows WPF runtime observations.

| Whole executable file | Lines | Branches |
| --- | --- | --- |
| `FamilyTypefaceCollection.cs` | 123/123, 100% | 46/46, 100% |
| `FamilyTypefaceCollectionResources.cs` | 8/8, 100% | 0/0, N/A |

Both files are selected with `ranges:null`; no source-range exclusions reduce the denominators. Each applicable per-file measure exceeds 98%. The report SHA-256 is `ee1a31e4edbf1a7ce9c5eec1b65267401dc309a8cf80cf16baeafec87d941d5f`. The report's low assembly-wide percentage describes unrelated executable source, while this gate explicitly selects the complete two new files. Caller replay supplies no production coverage; the separate instrumented fixture supplies the measured coverage.

Six resource keys in 14 catalogs yield 84 values. Source review checked all values against original neutral source/XLF targets. Passing actual tests exercise all 14 cultures against loaded resources, formatting, and independent neutral/French literal anchors. Independent exact-text checking of every translation remains source-review evidence, not 84 separate test-owned literal oracles. Resource data has no executable coverage denominator.

## Boundaries and provenance

The v2905 qualified-attribute supplement compares the genuine and canonical collection captures with `/tmp/attribute-owner-gate-v2846`: `/tmp/collection-qualified-v2905-compare` reports PASS, exact qualified attribute-contract equality, one reference attribute, one candidate attribute and no differences. This supplements raw metadata for the observed attribute only. The shared tool's named-member declaration-type caveat remains: it does not separately encode `FieldInfo.FieldType`/`PropertyInfo.PropertyType` identity. This is not arbitrary-attribute closure or a claim that the map's separate physical-owner negative control was rerun for collection.

Independent fixture review `/tmp/font-fixture-review-v2895/REVIEW.md` accepts bounded source binding, actual-DLL execution, restoration and whole-file coverage. It accounts for all 49 collection bodies and all 31 map bodies. Each fixture restored 160 recursive DLL/PDB/manifest files byte-equal and passed its final guard. Root subsequently retired expanded fixture binaries into the original `precoverage-closure.tar.gz`; `evidence/RETIREMENT.txt` and the three `retirement-*.log` records retain the backup/current/tar comparison. Historical pass receipts do not assert that retired binaries remain expanded.

The shared [source-only evidence archive](../font-family-map-2026-10-18/FONTCOHORT-source-evidence.tar.gz) is stored with the Map dossier. See its [shared archive status](../font-family-map-2026-10-18/README.md), [postseal acceptance](../font-family-map-2026-10-18/POSTSEAL-ACCEPTANCE.md) and [independent replacement review](../font-family-map-2026-10-18/independent-review-v2955.md). Replacement acceptance is `PASS (independent review V2955)`; the companion records retain the passing acceptance. The v2936 seal's complete-snapshot claim was BLOCKED by independent v2945 review for 49 unmapped generated-source origins; preserve that historical archive/review the replacement retains all 49 origins and all 1673 snapshot files. This retention defect did not demonstrate omitted PDB documents or measured executable bodies.

The shared archive retains immutable preseal pending documents. This postseal record and its acceptance/review companions supersede those pending states without rewriting sealed bytes. Main source/document pin receipts refer to the recorded earlier snapshot, not these later documentation bytes. The minimal public source packet is `validation/FamilyTypefaceCollectionParityV2910` at repository root.

The canonical readonly `ICollection<Typeface>` constructor, `_innerList`, lazy materializer and readonly mutation guards are omitted together. The dependency lacks the real `FamilyTypeface(Typeface)` metrics constructor and its native metrics production. Every state reachable through the retained actual constructor is mutable; `IsReadOnly == false` describes that state set. Restore real metrics production and the complete readonly construction/materialization/guard path before introducing a producer of readonly states.

No public construction, `FontFamily` owner path, native readonly behavior, font discovery/loading, shaping, layout, rendering, formatter integration or full nonpublic ABI/layout parity is claimed. Earlier source-only v2762 research, v2767 implementation and v2777 review are provenance inputs, not substitutes for the actual gates above. Replacement archival measurements and fresh independent extraction review must be recorded separately when completed.

Authority is dotnet/wpf v10.0.13, commit [`4726a1a94599e1c2aa090f5326e2ca930f016c7d`](https://github.com/dotnet/wpf/tree/4726a1a94599e1c2aa090f5326e2ca930f016c7d). `/tmp/family-collection-research-v2762` retains 28 unchanged canonical source/resource/license files, including neutral Strings.resx, 13 original XLF catalogs and the full MIT license. Derived source retains licensing headers. `SOURCE-SHA256SUMS` and `ARCHIVE-SHA256SUMS` identify the originals.

| Authority input | SHA-256 |
| --- | --- |
| Canonical source archive | `468c6d66698d00c1e7fbb42c777cfb3c2f6d9af59c4742a4c6fe6ea4d151ecac` |
| Original FamilyTypefaceCollection.cs | `7326070aa1446680c708e38e94d7b12c4feb9f15f5f9709ba823273e19c34999` |
| WPF MIT license | `ae48df11a335dc1a615f4f938b69cba73bcf4485c4f97af49b38efb0f216353b` |
| Genuine reference capture v2770 | `80a78b440b60a24ac5064812c1d1c8e63759bbfb0335d7562a8479216fc33c0a` |
| Genuine runtime capture v2770 | `1adc8cea759ef487fa8023b719ddca9311c328d00fd6b797d6c0e8f3c6d29c40` |

This private documentation follow-up performed ordinary read-only shell/source inspection and prepared proposed Markdown/navigation only. It ran no managed program, build, test, authored script, syntax check, Git operation or new verification seal, and wrote no live documentation. Root supplied and executed the actual receipts described above.
