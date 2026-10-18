# FONTCOHORT v2936 independent archive review

Verdict: BLOCK the complete-snapshot retention claim pending resolution of the concrete omission below. Mechanical archive integrity and the bounded retained execution evidence pass. No demonstrated missing executable body in the four measured product files was found.

Archive: /workspace/scratch/fontcohort-sealed-v2936/FONTCOHORT-source-evidence.tar.gz
SHA-256: 485c7ac705d6de8856426cc92d39d9f10c112ab91ffa9b06178ca696cc4bcce6
Size: 3,770,278 bytes, below 8,388,608 bytes.

## Required correction

The retained physical snapshot /tmp/recovery-v2860-sources contains 1,673 regular files. INPUTS.tsv maps 1,624 distinct files from it. The remaining 49 files are listed in unmapped-snapshot-files.txt; unmapped-content-check.tsv records their current SHA-256 and CAS presence. Forty-six rows have content absent from the CAS; three have duplicate content retained elsewhere. Missing rows are generated NuGet props/targets, satellite assembly metadata source, and build-task/facade generated sources. They are not among the six-pair receipt's 1,181 PDB documents. Thus this is a retention/scope defect, not evidence that the measured product-body coverage omitted a point.

The archived sealer README explicitly says the complete retained source snapshot is kept, and RETENTION.md says the full snapshot remains. Either retain the remaining text origins under safe numeric logical names in a new seal, or explicitly qualify the selected snapshot scope without claiming complete retention. Do not claim v2936 contains all snapshot files. Preserve these v2936 bytes and the earlier failed attempts as historical evidence.

Secondary wording correction: the Collection validation snapshot says raw equality includes explicit-interface metadata. FullMetadata.cs selects methods/accessors by public/protected visibility and does not capture the private explicit implementations as method rows. Final acceptance prose should say public/protected captured metadata and implemented-interface inventory; explicit operation behavior is covered separately by tests/replay. This does not invalidate the measured raw equality.

## Passing independent checks

- Archive and existing extracted directory inventories exactly agree with the sealer inventory: 2,089 regular files, comprising 2,086 CAS blobs, INPUTS.tsv, RETENTION.md and PAYLOAD-SHA256SUMS. No nonregular archive member or extracted symlink was found. All 2,088 payload manifest checks pass. Direct tar comparison reports only expected Uid/Gid differences from deterministic owner 0 and --no-same-owner extraction; there are zero content/size/mode/time differences.
- All 3,686 INPUTS rows independently match their current physical-origin SHA-256, retained blob SHA-256 and blobs/<sha>.source identity. Logical paths are unique, and none has bin/obj/frozen/.git/TestResults components or DLL/PDB/key/archive extensions. File-type inspection found source/text, including retained shell source, with no native/managed binary or private key payload.
- All 58 fixed external identities currently hash-match. They remain external; this archive is not a self-contained executable distribution or complete build/runtime closure.
- Six retained actor DLL/PDB pairs and all 1,181 source documents match the receipt and both snapshot/retained-source origins. Module counts are 8, 154, 5, 124, 457 and 433. All 22 PDB-referenced generated /obj/ sources are mapped to safe identities/generated-snapshot/sources/NN.source logical names without dropping physical origins.
- Actor directory has 45 files: 42 payload rows plus three manifests. All ACTOR/CANDIDATE/SUPPLEMENTAL hashes pass. Baseline/supplement manifests have 8+2 rows; there are 10 top-level DLLs, six PDBs and 26 satellite DLLs. The old 44-row estimate is not used.
- All 52 current-main source/document pins and 17 selected current output identities match. Main context remains root's source/output attestation, not independent current-main managed-PDB provenance or historical runtime-hash proof. Actor2860 is distinct from main.
- Actual-main receipt/log chain passes: strict build 82.8695389 seconds with zero warnings/errors; Map 8/8 at 471 ms; Collection 13/13 at 466 ms. The separate earlier timed-out main build is retained as failure evidence.
- Whole-file coverage receipts select ranges:null and all points covered: Map 109/109 lines, 68/68 branches; Collection 131/131 lines, 46/46 branches. Retained raw/gate line sets agree. Existing independent fixture review accounts for 31/49 bodies and clearly limits coverage to reported executable points of the pinned files. Zero branch denominators are N/A.
- Six fixture reports show .NET 10.0.13 and Map plain/coverage/restored 11/10/1 passes, Collection 14/13/1 passes, all other outcome counters zero. Each fixture's postbuild/precoverage/restored 160-row manifests are identical, restoration exit is zero, and retirement logs retain the historical verified transition. No current expanded fixture-output claim is made.
- Genuine-reference frozen caller replays report actual dispatch, 468 and 174 checks, with actor/caller identities retained. Map 26, Collection closure 16 and Collection caller 11 negative logs have diagnostics and no negative result JSON. Success wrapper receipts and bounded outer-pin control semantics are retained.
- Raw metadata results are passed/rawEqual with 413/203 and 503/235 rejected leaf/cardinality mutations. Qualified supplemental source compares the complete typed contract, and retained Map two-attribute and Collection one-attribute results remain distinct. Named-member declared FieldType/PropertyType and arbitrary attribute shapes remain outside the supplement.
- Six installed-document snapshots, actual-main source/build/test context, public-map sources, genuine source/license/provenance, tool source, failures and independent prior reviews are mapped into CAS. Preseal pending wording is deliberately historical; an external postseal acceptance record must supersede it without rewriting sealed bytes.

## Review limits and method

Read-only ordinary shell, tar, jq and hash/file inspection only, with review artifacts written solely under /tmp/font-archive-review-v2945. No Python, managed program, build/test/gate, authored script, syntax check, Git operation or live write was executed. Reused root's existing extracted tree to avoid a duplicate extraction, independently checked its full inventory and payload hashes against the exact archive, and inspected tool/product/source/evidence semantics. Existing managed receipts were reviewed, not rerun.

No Windows WPF runtime observation, native font behavior, rendering, owner reachability, full private ABI, complete compiler-input/runtime dependency closure or arbitrary qualified-attribute equivalence is established. The mutable Collection has no public construction path; intentionally omitted native readonly production and Map internal matching dependencies remain documented. Root owns final publication/unsigned commits after resolving the retention claim and recording acceptance.
