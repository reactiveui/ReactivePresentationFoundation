# Independent inventory evidence audit v2539

PASS for source-level and retained-evidence publication review. No blocking discrepancy found. This audit used read-only shell/source inspection, raw JSONL aggregation and physical SHA-256 checks; it did not execute managed code, builds, tests, Git, authored scripts, or product writes. Existing root execution receipts were inspected, not rerun.

## Independent totals

| Evidence | Derived count |
| --- | ---: |
| Reference assemblies / candidate scanner assemblies | 22 / 6 |
| Reference types / present / absent | 2,428 / 880 / 1,548 |
| Reference declared member rows | 37,100 |
| Reference rows on present types | 13,456 |
| SDK signature matches / strict declared-row matches | 9,604 / 9,363 |
| SDK gaps / strict gaps on present types | 3,852 / 4,093 |
| Candidate types / declared rows / candidate-only types | 976 / 11,181 / 96 |
| Member-gap records | 169 |
| Same-SDK signature strict declaration differences | 241 |
| User-owned excluded reference types | 2 |

Counts were first aggregated from type-comparisons, then independently recomputed from reference-declarations and candidate-declarations using per-type SDK and exact-member sets. Both agree. Member-gaps independently gives 3,852 SDK rows plus 241 same-SDK strict differences = 4,093. All nine checked publication-summary totals agree. Missing-type members are intentionally absent from member-gaps JSONL; the 23,644 rows on absent types remain in reference-declarations/type-comparisons. Counts include methods and accessor/property/event rows and are not functional completion percentages.

## Identity, source and guard evidence

The original expanded-inputs.json remains SHA-256 `602097f322cc701100affe4bacfedbce346ded325d2cd5aa4c8c617bb2280581`. Direct byte comparison of its intact reference property block with new guardinputs.json succeeds, preserving all 22 entries, whitespace and policy. System.Printing remains the sole ReferenceAssemblyAttribute exception. All 2,924 reference/candidate/evidence physical pin occurrences match both size and SHA-256. Scanner execution input SHA-256 and planner input/embedded manifest agree: `289110d1ec6b1c99cbe951d2950b50c96614dd5f65f2128a7d5a355d2cef94fd`.

Accepted cohort is `typography-v2497-accepted`. The eight manifest actors are PresentationCore, PresentationFramework, WindowsBase, RPF.WindowsBase, RPF.Core, System.Xaml, ReactiveUI.Primitives and AngleSharp. Scanner consumes the first six only. Complete actor file enumeration is 44 files, including 10 root DLLs and 26 satellite resource DLLs. Complete source snapshot enumeration is 1,689 files. Both physical file sets equal the provenance sets.

Identity receipt has six DLL/PDB modules, 1,159 document occurrences and 1,154 unique path/checksum pairs. Module occurrence totals and scanner metadata MVIDs agree with the receipt. Source review confirms the guard checks DLL/PDB hashes, MVID, CodeView/PDB GUID/stamp/age, physical PDB documents and retained/snapshot source checksums, independently of receipt assertions. This audit verifies retained pins and source logic; it does not claim a new independent PDB parser execution.

Both canonical digests independently recompute exactly:

- v1 `195106cd2dc245b78cc036b91437dc6b5a34a85762c785568119bfaf7e5d8d8e`: sorted distinct PDB-bound source checksum triples plus 12 DLL/PDB artifact hash pairs.
- v2 `a7024b51d7e1683333a5bf7b1a22f702b519cdefc86a013269815ac94632fc18`: v1 plus every snapshot and actor file path/hash/length. Retained files without PDB documents are pinned bytes, not proof they were compiled.

`0dea01b4fab3741285b3db29ffefd650be037d55` is comparison-base context only. `producerGitCommitVerified=false` is correct; stale informational version strings do not identify an exact producer Git build.

## Planner and controls

Independently derived all 1,557 prerequisite edges from raw reference bases, direct interfaces and containing types. Every derived prerequisite set equals the worklist set; all 2,428 IDs are unique, ranks are sequential and every prerequisite ranks before its dependent. This proves the published graph is acyclic. Generic definitions are normalized; generic member-signature dependencies are outside this graph.

Top selections are DispatcherObject, DependencyObject, Freezable, IQueryAmbient, IAddChild, ValueSerializer, MarkupExtension, IUriContext and INameScope. Presence does not close prerequisites. The first absent item is EventSetterHandlerConverter at rank 165, followed by BamlLocalizer and ParserContext. No type is certified complete; this ordering does not supersede separately authorized in-progress implementation.

All five new guard/scanner/planner-self-test/planner/summary receipts show exit 0, no timeout. The separate guard control corpus has exactly 17 cases: one positive exit 0 producing a manifest, and 16 negative exit 134 receipts, each with its specific expected diagnostic in actual stderr. All invocation before/after input manifests match. Every retained restoration receipt matches baseline; baseline/final clone inventories match. Authoritative before/after inventories match and their physical SHA-256 checks still pass. Existing-output sentinel hash still matches. See controls.json for each diagnostic.

## Publication qualifications

The raw scanner summary retains historical “four pinned WPF references” / “Only four WPF assemblies” wording. Preserve that artifact; publication-summary.json already corrects its headline scope to 22 references/six candidates. The accompanying scope-correction.json explicitly supersedes both historical scope statements without changing raw evidence.

Scanner owner matching uses normalized RPF aliases (all 880 present rows match its logical-owner rule). This is not an independent physical owner/forwarder certification. Named signature types omit assembly qualification; raw identities/scopes/forwards are separate evidence. Declared-placement gaps may be satisfied through inheritance. Nullable annotations/custom attributes, complete transitive generic substitution, behavior, platform execution and rendering are not established by these counts.

CharacterMetrics.cs and related resource files exist in current main source, but no CharacterMetrics file is in the accepted old snapshot and neither CharacterMetrics nor CharacterMetricsDictionary appears in candidate declarations. Both remain absent in this frozen inventory (21 reference rows each). This is intentional cohort separation, with no claim about the current assembled product. WebBrowser and BrowserInteropHelper are excluded user-owned work; their retained inventory rows confer no implementation authorization.
