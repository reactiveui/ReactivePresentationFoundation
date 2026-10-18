# LanguageSpecificStringDictionary post-seal acceptance — 18 October 2026

The portable dictionary slice is accepted within the [dated validation record's](README.md) scope. This separate acceptance binds the final immutable source-only archive, the successful installed-main context and the fresh independent final review. It supersedes pre-seal PENDING wording retained inside the archive. The archive is preserved unchanged; this acceptance and the later review are intentionally external to it.

## Immutable archive and independent review

| Item | Final identity or result |
| --- | --- |
| Durable archive | [DICTIONARY-source-evidence.tar.gz](DICTIONARY-source-evidence.tar.gz) |
| SHA-256 | `f872aafe2df8c1c49dc8fa3facd5a72ffbcb3bd0422cb9d0a7b1bb7dc505acde` |
| Archive size | 3,390,152 bytes; below the 8,388,608-byte limit |
| Input mappings | 3,451 rows: 3,371 fixed + 71 completed + 9 sealer/self inputs |
| `INPUTS.tsv` SHA-256 | `60f85f929ab17e8e26005c0384c94fbf5b0c6e29c1748b6cf6a6b77781012748` |
| Unique CAS blobs | 2,011 |
| Payload files | 2,014 physical files: 2,011 blobs plus `INPUTS.tsv`, `RETENTION.md` and `PAYLOAD-SHA256SUMS` |
| Payload checksums | 2,013 entries plus the checksum manifest itself |
| `PAYLOAD-SHA256SUMS` SHA-256 | `527d7fd24daeb4b2eb8ab528d5eb03190c15d13b4edd5d5f61d8d1f2bdeca4c2` |
| Full frozen snapshot | All 1,694 snapshot entries retained |
| Frozen PDB source proof | All 1,180 documents retained and joined to source/snapshot SHA values; successful six DLL/PDB pair receipt |
| External omissions | 60 SHA/size-pinned entries; all independently rechecked at review time |
| Fresh independent final review v2998 | [PASS, no blocker within the reviewed boundaries](FINAL-REVIEW-v2998.txt) |
| Review SHA-256 | `8b44fc23d3d0f7d0382d9fc7869e805f4cd5100ea2e4b16ca0035a5b3e2b2ee4` |

The independent v2998 reviewer checked the actual final archive and extracted payload, every payload checksum, exact archive/extracted inventories, safe member grammar, absence of links/special members and binary/archive payloads, all input hashes/CAS sizes and all omission pins. Review also checked retained sources, receipts, coverage, metadata, controls, current main context and documentation boundaries. It was a read-only evidence/source review; it did not rerun managed programs, builds or tests.

The archive's `INPUTS.tsv` columns are SHA-256, byte size, original physical origin, case-preserved logical alias and CAS member. Resolve a historical source or receipt by its origin or alias and read the fifth-column member; original `/tmp` and scratch locations need not survive to inspect retained text. For example, `completed/000005.source` resolves the main context, `completed/000006.source` the root attestation, `completed/000001.source` the controls review, `completed/000016.source` the successful main build receipt and `completed/000020.source` the successful main test receipt. `sealer/OMISSIONS.tsv` records external omitted inputs and their pins. Those external binary/archive bytes are not distributed by this source-only dossier.

## Accepted measured evidence and boundaries

Installed-main strict build v2980 passed with zero warnings/errors, and actual main run v2984 passed nine dictionary tests with zero failed/skipped. Caller controls v2971 passed two positives and 28 exact-cause negatives; independent controls review v2973 passed. Root executed context helper v2974 successfully and adopted its retained main source/output attestation. The final review independently rechecked all 171 recursively listed physical current DLL/PDB SHA/size identities and exact current output inventory.

| Retained completed evidence | SHA-256 |
| --- | --- |
| Main context | `6f20b4b3df9d848154b45459eb8fc44c6c8f2e943bcfb4262b59fc39f61d280b` |
| Main source pins | `24d7b32944c17449fd6b9d0665f1e08d35d47017f064d1bb9e9995423c053176` |
| Root main source/output attestation | `049c487d891aca003ee948ca55318f5cffc969ede14f493530818c64e469f239` |
| Independent controls review v2973 | `2975c1cf5ba8eea924fdd513b277ca37641ed9be4c2f8201e857c54f87ac0160` |
| Main build receipt v2980 | `cbe6ba0c7b3b0c17b7fb210d5ac34e01f771a558e9906872d9dcc60bd974cc35` |
| Main test receipt v2984 | `c8aa3f00877b003e510e1f697f267b722cbc2d2b840d96968091f40d15138545` |

This main binding is root-reviewed source/output attestation, not a new independent main PDB provenance claim or proof of historical runtime hashes. Frozen v2937 actor identities and their six-pair/1,180-document PDB proof remain separate from current main outputs. No complete compiler-input or runtime/native/satellite closure is claimed.

Coverage remains exactly two whole product C# files, `ranges=null`, 148/148 executable lines and 36/36 branches; the resource helper's zero branch denominator is N/A. The immutable executed fixture passes nine behavior tests plus a separate actor/resource guard. Fixture test SHA-256 `aceddf72ee6cc8166a48dcba6e8fd2263bf39e98164cc870146520d728a53252` and final styled main test SHA-256 `74e7999e02fd6bc1f9e7453b4e33aa38a744211ca6e42a0070c2009c56a3c3db` remain separately pinned. Root adopted style equivalence for nine methods/157 lexical assertion sites; there is no new coverage measurement for the styled main test bytes. Frozen caller bitmap 1023 denotes ten completed sections, not an assertion count. Raw/qualified metadata and negative-control claims retain the bounded schemas and exact-cause distinctions in the dated record.

## Historical documents and remaining scope

Archived v2986 installed-document mirrors, public packet README/SOURCE-SHA256SUMS, the root context attestation and sealer preparation notes describe their pre-seal state. Their then-pending archive/extraction/acceptance language is historical. This acceptance and final review close those gates without an impossible self-reference or archive rewrite. Historical failed builds/launcher attempts remain failures; obsolete v2944 binding metadata does not replace the executed fixture binding. Commit and publication actions are separate from this source/evidence acceptance and are not asserted here.

The implementation has no public constructor/factory and supplies no public `FontFamily.FamilyNames` or `Typeface.FaceNames` owner path. This acceptance establishes neither genuine Windows execution nor native fonts, font resolution, metrics, shaping, layout, rendering, formatter integration or full WPF parity. Genuine source authority, attribution and full MIT licensing remain retained as recorded in the dated validation record.
