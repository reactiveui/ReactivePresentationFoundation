# Independent final dictionary review v2731

PASS — no blocking source, evidence, archive-integrity, documentation-scope or repository-footprint defect found in the reviewed snapshot.

Reviewed the archive by ordinary shell extraction into the new private directory `/tmp/dictionary-archive-review-v2731`, independently of the sealer's extraction. No managed execution, build, test, authored-script execution, syntax check, Git operation or live repository write was performed. Runtime conclusions below describe retained root receipts; this review independently checked their source/hash/count consistency.

## Exact archive and inventories

- Archive: `/tmp/character-metrics-dictionary-sealed-v2728/evidence.tar.gz`; 2,593,440 bytes; SHA-256 `826e391e5a9aa893d2d7adcfb7f73c47d252820bec49955cd56ffd90d9682256`.
- Exactly 1,444 regular archive files and 75 directory entries. No duplicate regular names, traversal names, links or special-file entries. The regular-file set equals 1,443 PAYLOAD-SHA256SUMS entries plus that manifest itself; all 1,443 hashes pass.
- All 1,437 INPUTS.tsv physical-origin hashes and byte comparisons with their archived destinations pass. No malformed three-column origin rows.
- All 43 OMITTED-BINARY-INPUTS.tsv hashes match actual external inputs: ten actor DLLs, six actor PDBs, 26 satellite DLLs and one frozen genuine-SDK caller. The eight required actor entries, two supplemental entries and 44-row full actor manifest all verify. The four verification-tool hashes and public-build-key hash also verify; their files are not redistributed.
- All archived files pass PE/ELF/portable-PDB header rejection checks. No DLL, PDB, executable, signing-key or nested binary/archive suffix is present. MIT license and canonical source provenance are retained.
- Public packet: 59 files, 58 SOURCE-SHA256SUMS entries, all verified; byte-identical to the installed `validation/CharacterMetricsDictionaryParityV2647` directory. Relocated packet execution is correctly unclaimed.

## Source and identity

All six recorded DLL/PDB pairs match the physical frozen actor. All 1,163 retained document rows have matching hashes, byte lengths and physical snapshot bytes: Core 8, System.Xaml 154, RPF.WindowsBase 114, WindowsBase 18, PresentationCore 439, PresentationFramework 430. Every source origin is `retainedSnapshot`; no embedded-source provenance is invented. The reviewed PDB tool source verifies PE/PDB identity and deterministic checksum before document hashes; this review did not rerun that managed tool.

The two complete product files and fourteen resources match live main and the immutable snapshot. Selected PDB document rows 000341 and 000342 bind dictionary SHA-256 `5fb8fa831c13380163abd718e551ca864151af1b6b2c433f8ad1c66961ebee14` and accessor SHA-256 `93c628c52ae5943f8639c2d34b5c64d43d793c223e7db1bc02aa8452f496ca6e`. The final dictionary differs from the v2621 source reviewed by v2607 only by three multiline formatting changes. Direct source inspection preserves canonical sparse storage, supplementary lookup quirks, validation order, virtual Equals direction, copying, hexadecimal accumulation, live enumeration and Reset behavior. No public constructor or invented public API was added.

All 112 resource values independently compare exactly with the selected canonical neutral/XLF values, eight per each of fourteen files. All fourteen compiled-resource assembly identities match external actor files. Resources remain outside executable denominators.

Final integrated test SHA-256 `f982790caee6b29594f6cc9a0fa42d28c564ffdb624d6b9a0b1dc6d214b9a4d5` matches live main; twelve methods and 224 assertion sites remain. Reviewed the retained measured-to-final diff: extracted helpers preserve the original checks and failure behavior. Measured fixture and final integration test revisions remain separate.

## Evidence checks

- Independently compared genuine/candidate raw contract objects: exact equality. Retained mutation receipt records 703 rejected leaf and 351 rejected cardinality mutations.
- Retained plain, covered and restored-closure logs show 13/13, 12/12 and 1/1 respectively, each with zero failures/skips. All 159 restored DLL/PDB identities still verify against physical fixture outputs.
- Independently aggregated class-level Cobertura source lines, including the nested enumerator, and compared every row with the coverage receipt: 226/226 executable lines and 136/136 branches. Dictionary contributes 216 lines/136 branches; accessor contributes ten lines and zero branches (N/A). Both selections use null ranges.
- Genuine SDK caller SHA-256 `87c39175dd1b7912baa34bc19987a23b01579c4a3006521951a0852b6b072ac3` matches physical bytes. Official-reference build configuration/resolved references, guarded actual internal construction and retained replay consistently establish exactly 160 dispatched checks against the frozen eight-actor closure. No Microsoft runtime or public consumer construction claim follows.
- Positive guard receipt accepted eight actors without dispatch. All fifteen negative logs have the expected specific causes: eight missing physical actors, six manifest alterations and one changed/truncated assembly. The driver confirms fifteen rejections.
- Successful current-main build v2709 records exit zero, 0 warnings/0 errors; v2717 records twelve successful tests. Earlier v2699 remains a 180-second timeout with exit 137. Earlier final-producer build/run and failed histories remain distinct.

## Documentation and readiness

The four installed documents match their archived copies. Consumer guidance is readable and explicitly states the internal-only construction boundary, BMP storage, canonical quirks, scoped validation and exclusions. The dated record correctly separates actor2647's earlier baseline from later current-main integration. PARENT.txt contains only a root-supplied unsigned parent and explicitly disclaims Git verification or an invented actor source head.

The archived documents' seal/extraction-pending language truthfully records their pre-review state. This PASS clears the independent review gate for this exact archive; root may now update the public completion record with this archive hash and review result. Any later document-only completion edits should remain clearly subsequent to this sealed snapshot. Windows behavior, other targets, installed-package use, font ownership/engines and full WPF parity remain unclaimed.
