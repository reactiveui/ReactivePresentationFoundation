# LanguageSpecificStringDictionary validation — 18 October 2026

**Measured portable product/fixture builds, tests, exact metadata, caller replay and whole-file fixture coverage PASS within the boundaries below. Installed-main strict build v2980 and nine tests v2984 PASS. Two caller positives and all 28 exact-cause negative controls v2971 PASS; fresh independent controls review v2973 PASS. Root main source/output context v2974 and fresh independent final archive review v2998 PASS.** The [consumer guide](../../language-specific-string-dictionary.md) describes backing storage and collection behavior. [Post-seal acceptance](POSTSEAL-ACCEPTANCE.md) identifies the unchanged [source-only archive](DICTIONARY-source-evidence.tar.gz), exact counts and review pins, superseding historical pending wording in its archived pre-seal documents. Commit/publication status is separate from these measured gates.

## Candidate and evidence identity

The durable [source-only archive](DICTIONARY-source-evidence.tar.gz) retains the full frozen actor source snapshot and source/identity receipts. Its `INPUTS.tsv` resolves every historical physical origin and logical alias to a retained CAS blob; private paths below identify original runs, not required durable locations. Frozen actor manifest SHA-256 is `c38511abdb4d8bd729ba689f16d38659aa6ad6c519837200483fe4746d498ac1`. Its `PresentationCore.dll` SHA-256 is `3ae25dc59d6939a18efaa62cb24a96dced126eb1326902e5bbba1be3f59cd622`, MVID `152fa9b3-12ab-4441-86f1-f256a0d4af7b`. The successful identity/all-source receipt binds six DLL/PDB pairs and **1,180 PDB documents**, not the earlier expected 1,183. These identities describe frozen actor v2937, not the newly built main binaries. Root executed main context helper v2974 successfully; final review v2998 rechecked all 171 recursively listed current physical DLL/PDB identities against the exact output inventory. This is root-reviewed main source/output binding, with no independent main PDB provenance, historical runtime hash proof or complete compiler/runtime closure claim.

Two product C# files provide executable code; 14 resource catalogs contain six diagnostic keys each (84 values). The sealed public type has ten ordinary public methods, five properties and six accessors, no public constructor/factory and no additional `IReadOnlyDictionary` interface. Its sole internal constructor retains `IDictionary<XmlLanguage, string> innerDictionary`. Seven `CLSCompliant(false)` placements and nullable-oblivious reference metadata remain canonical.

| Actual source | SHA-256 |
| --- | --- |
| `LanguageSpecificStringDictionary.cs` | `f5cdd72ff1b01ed77b276d3a59ff164faff0d3a4b8c909cbef9a88329de66646` |
| `LanguageSpecificStringDictionaryResources.cs` | `1eadee449242999ec15a3db9625ae32fcc5e8bf0ee411fdc7c10b6719e5047c2` |

Product, focused fixture `ProposalSources`, PDB receipt and coverage gate bind these same two product-file bytes; the installed main product files remain identical. The immutable executed coverage fixture v2944 uses test SHA-256 `aceddf72ee6cc8166a48dcba6e8fd2263bf39e98164cc870146520d728a53252`, including the five explicit `KeyValuePair<XmlLanguage,string>` arguments adopted for actual v2946 compilation. Final main test source v2976 has SHA-256 `74e7999e02fd6bc1f9e7453b4e33aa38a744211ca6e42a0070c2009c56a3c3db`. Root reviewed its full style diff for retained behavior: nine test methods, 157 lexical `await Assert.That` sites, rank probes and all five explicit pair-removal fixes. Changes cover constants, static lambdas, target-typed creation, layout and narrowly justified test-performance suppressions, plus removal of inactive CA1031 suppression. This is root-adopted style equivalence, not a new coverage run on the final main test bytes. The 157 sites are not a dynamic assertion count. Historical `root-binding-v2944.json` retains obsolete pre-execution binding metadata and must not be used as final binding; the executed fixture and its measured coverage remain unchanged.

## Measured gates and acceptance status

| Gate | Actual result and boundary |
| --- | --- |
| Strict canonical product build v2934 | PASS, 0 warnings/errors; build-reported 49.89 s, wrapper 50.2724 s; separate from installed-main acceptance |
| Strict actual fixture build v2946 | PASS, 0 warnings/errors; build-reported 12.02 s, wrapper 12.3976 s; SDK/TUnit analyzers enabled; does not establish full-repository Roslynator checks |
| Plain actual fixture v2949 | 10/10 PASS, 519 ms: nine behavior tests and one actor/resource guard; none failed/skipped |
| Covered fixture v2957 | Nine behavior tests PASS, 1.310 s; guard excluded during instrumentation |
| Restored guard v2957 | One guard PASS, 520 ms after restoration; none failed/skipped |
| Whole-file coverage v2959 | PASS, 148/148 executable lines (140 dictionary + 8 resource helper), 36/36 branches; 100% each; resource zero-branch denominator N/A |
| Raw metadata v2951 | PASS exact candidate contract equality with retained genuine reference/runtime contracts; 703 leaf and 351 cardinality mutations rejected |
| Qualified attribute comparison v2956 | PASS, nine attributes equal in the bounded v2846 schema: DefaultMember, seven CLSCompliant and Out; defining assembly, constructor and argument owners agree |
| Frozen genuine-SDK caller v2958 | PASS on portable candidate, runtime 10, ten behavioral sections, completion bitmap 1023; **1023 is not an assertion count** |
| Independent actual-source/evidence review v2962 | PASS in bounded source/evidence scope; no managed commands rerun by reviewer |
| Caller controls v2971 | PASS, two positive receipts and 28 exact-cause negatives with no negative receipts; wrapper 19.6769082 s; 28 forensic sets retained |
| Fresh independent controls review v2973 | PASS, actual logs/provenance/source reviewed; current rehashes of 45 actor-directory files, seven host-output files, launchers and frozen caller pass; no independent managed rerun |
| Installed-main strict build v2980 | PASS, 0 warnings/errors with repository analyzer configuration, Release/net10.0 main test project and dependencies; build-reported 79.27 s, wrapper 79.7273198 s; not an all-framework/full-repository test run |
| Installed-main focused tests v2984 | PASS, nine succeeded, zero failed/skipped, 676 ms test duration (1.2791609 s wrapper), actual main output under runtime 10.0.13 |
| Final main source/output context binding v2974 | PASS, root execution and retained attestation; all 171 physical DLL/PDB identities rechecked by v2998; no independent main PDB provenance or complete compiler/runtime closure claim |
| Final durable source-only evidence archive and fresh independent extraction review v2998 | PASS, immutable archive SHA/size/counts and separate review bound in [post-seal acceptance](POSTSEAL-ACCEPTANCE.md); commits/publication remain separate actions |
| Other frameworks, installed-package consumers and genuine Windows execution | Unmeasured; outside this portable acceptance |

The scoped coverage manifest selects exactly both whole product files with `ranges=null`, no exclusions and `SkipAutoProperties=False`. Review v2962 matches all 64 method/constructor/accessor bodies across dictionary, six nested helpers and resource helper, including the resource static initializer and backing-view auto-property getter; all recorded bodies have line-rate and branch-rate 1. The broader assembly report is not a whole-assembly coverage claim. Coverage is corroborated by behavior tests rather than used alone as a quality test.

Behavior tests use actual BCL `Dictionary` and `ReadOnlyDictionary`, verify backing and live-view identity, mutation exceptions, null/type/language conversion and validation precedence, missing/unsupported/malformed keys, null backing and preexisting null values, exact argument types/parameter names, copy capacity/type/rank/lower-bound arrays, empty-view bypass versus populated-view failure, inactive enumeration context, mutation invalidation and fresh `Reset`.

Independent extraction matches all 14 actual resource catalogs to retained canonical TSVs and independently re-extracted original neutral/XLF text: six keys each, 84 original values. Product, fixture proposal and expected catalogs are byte-equal. Separately, the actual guard checks exact neutral and 13 compiled satellite streams, locations/identities, keys and values without fallback. Diagnostic tests exercise emitted exceptions and parent/invariant fallback. This is portable source-derived behavior, not a Windows oracle.

Raw and qualified metadata comparisons have distinct scopes. Qualified attributes use the bounded `rpf-qualified-attribute-contract-v2846.1` schema; there are no named arguments here, and the tool does not separately capture a named field/property's declared member type. Do not generalize this pass into unbounded attribute proof.

The frozen caller SHA-256 is `06bcc46fa354b1826e4b8733a4e9b378f109050ce4e679d903e44439db8436ca`; its manifest SHA-256 is `82487a43fa566297d2b5af40074b1fe808b9182f1b25b5a1c7561262ce6d4eec`. The host reflects the genuine internal constructor and supplies real BCL mutable/read-only dictionaries; frozen genuine-SDK caller code performs behavioral dispatch. This proves portable candidate replay only, with no localized satellite closure or production coverage measurement from that replay itself.

Controls v2971 are retained at `/workspace/scratch/language-dictionary-controls-v2971`, with process receipt/logs in `/tmp/language-dictionary-v2971-controls`. The 28 negatives comprise eight missing physical actors, six changed manifest forms, truncation, missing manifest, two actor-pin cases, four caller-pin cases, three caller-file cases and three resealed MVID/identity cases. Each has nonzero exit, its exact full diagnostic line, absent success receipt and a forensic set. Six manifest mutations fail outer actor-pin equality; changed/duplicate/malformed caller pins fail the embedded seal; truncation fails actor SHA-256. These do not establish deeper parser branches. The resealed empty-MVID/wrong-simple-name/wrong-WPF-version cases passed early seals before their intended identity rejection. Mutant binaries are retired. Fresh independent review `/tmp/dictionary-controls-review-v2973/REVIEW.txt` confirms the bounded evidence and current original-input rehashes; it is an evidence review, not a managed rerun.

Historical main build `/tmp/language-dictionary-v2968-main-build` timed out at 180.1857787 s (exit 137). Retry `/tmp/language-dictionary-v2972-main-build` failed with 35 unique test-style diagnostics (exit 1, 87.3412478 s); neither is a pass. Style-corrected v2976 source preceded the successful `/tmp/language-dictionary-v2980-main-build`. Root launcher mistake v2983 tried to start the net11 helper with runtime10 (exit 150); no test process started. The corrected v2984 launch used the SDK11 helper to invoke the runtime10 child, and `/tmp/language-dictionary-v2984-main-tests` records the actual nine-test pass. SDK11 managed-source compilation and portable runtime10 execution do not establish Windows execution.

## Restoration, retirement and archive status

Review v2962 checked all 173 restored run files against `restored.sha256`, confirmed byte equality with `precoverage.sha256` and verified the precoverage archive. Root subsequently retired expanded fixture run/backup copies after fresh hash and tar comparison; there is no current expanded-file claim after retirement. Recoverable backup remains at `/workspace/scratch/language-fixture-output-v2944/evidence/precoverage-closure.tar.gz`, SHA-256 `8086a593c21098879ad942580fbfd14e85ef8cde10a38f73b3f72dd032670ecc` (173 archived entries). Documentation preparation read-only rechecked that archive hash and listing.

Installed-main build/tests, caller controls and root main source/output context have the measured receipts above; main binaries are not labeled as the frozen v2937 actor. The final [source-only archive](DICTIONARY-source-evidence.tar.gz) is 3,390,152 bytes, SHA-256 `f872aafe2df8c1c49dc8fa3facd5a72ffbcb3bd0422cb9d0a7b1bb7dc505acde`. Fresh independent [review v2998](FINAL-REVIEW-v2998.txt) passes. [Post-seal acceptance](POSTSEAL-ACCEPTANCE.md) records final inventories and scope. Archived pre-seal documentation and preparation notes retain their historical PENDING language unchanged; later acceptance supersedes those pending gates without rewriting the archive. Historical restoration and the external recoverable binary fixture backup remain separate evidence.

## Provenance and remaining owner gap

Authority is dotnet/wpf v10.0.13, immutable commit [`4726a1a94599e1c2aa090f5326e2ca930f016c7d`](https://github.com/dotnet/wpf/tree/4726a1a94599e1c2aa090f5326e2ca930f016c7d). Research retains unchanged MIT-licensed `CultureSpecificStringDictionary.cs`, original neutral `Strings.resx`, 13 original XLF catalogs, full license and source hashes. The implementation's `Evidence` directory retains dictionary source, license and research provenance. Derived sources retain attribution.

| Canonical input | SHA-256 |
| --- | --- |
| Pinned WPF source archive | `468c6d66698d00c1e7fbb42c777cfb3c2f6d9af59c4742a4c6fe6ea4d151ecac` |
| Original `CultureSpecificStringDictionary.cs` | `1976c7db5652dc158198d851a04d9554ad33fd58828aab0132b6f1155d6cc5fb` |
| Original neutral `Strings.resx` | `7a72f98b7f098b2a9a5264ece7a6f1506e5376216fa93707319075f9a88122af` |

The genuine reference PresentationCore identity is SHA-256 `bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5`, MVID `bdcaeba9-f472-4daf-93fa-96278e75bfdb`. The genuine runtime input is SHA-256 `0e605ccc78d7929eb8da4473cdcb6d7ef79db07b3f69e780745ae1f2aa5a6e31`, MVID `6cb5dedb-eea3-4832-9a08-c0225e9ff82f`. Metadata inspection identifies Microsoft inputs; it does not run their font engine.

This prerequisite creates no public constructor/factory or `FontFamily.FamilyNames`/`Typeface.FaceNames` implementation. Full owner work still needs genuine composite state, language matching, lazy typeface state and named/physical-font resolution. Mutable/read-only backing replay cannot establish those paths. Native fonts, font metrics, shaping, layout, rendering, formatter integration and genuine Windows runtime behavior remain outside this proposal.
