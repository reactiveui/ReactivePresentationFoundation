# PresentationFramework enum declarations — V225 preparation

This preparation selects exactly entries 0–19 from the frozen 49 missing-type list in [V224](../FrameworkEnumContractsV224/records/remaining-after-proposed-batch.json). The scope contains 20 public enum TypeDefs physically owned by canonical Windows Desktop 10.0.13 `PresentationFramework.dll`: 111 public field rows, comprising 91 named literals and 20 `value__` fields. Every underlying type is `System.Int32`; no selected type or field has custom attributes, and there are no literal aliases. Product promotion and actual acceptance remain pending root.

[ProductDraft](ProductDraft) contains only declarations with explicit canonical integer literals and the standard MIT header. [The preparation receipt](records/preparation-receipt.json) pins every source hash and exact destination path, including `Annotations`, `Annotations/Storage`, `Controls/Primitives`, `Controls`, and the `System.Windows` root. Fully qualified type identity distinguishes similarly named enums in other namespaces. Original selected XML members and the complete compressed canonical XML are retained. Draft documentation renders upstream reference identifiers as `<c>` text to avoid unresolved API references, wraps lines within 200 columns, and has no blank line before the closing enum brace.

The independent [physical inventory](inventory.json) enumerates public canonical ECMA-335 enum TypeDefs, including publicly visible nested types, without following forwarders. [Discovery](records/discovery.json) checks the V224 frozen actual pair and scans current source declarations. All selected types are absent from that actual PE and from exact namespace source declarations. The external temporary pair reproduces V224's recorded PE/PDB hashes and pairing identity; V225 retains JSON/hash evidence only. It does not retain a second actual PE/PDB copy. The frozen old PE is missing-declaration evidence, never an acceptance candidate. The residual 29 entries in [the remaining list](records/remaining-after-proposed-batch.json) exclude only this batch; sibling batches may select them independently.

The serializer, raw `MappingReader`, owner traversal, normalization, and diff sections are byte-identical to V224. Validate and Compare differ only by profile label. [Engine preservation](records/engine-preservation.json) records the section hashes. The immutable profile pins both scope copies, compiled type/row inventory, canonical PE, and canonical JSON. Normal `--compare` has no owner exemption and compares attributes, nullability, interfaces, inherited interface mappings, constants, flags, and raw decoded signatures/reference identities.

| Check | Preparation result |
| --- | --- |
| Metadata, proof, preparation helper builds | Zero warnings/errors; retained build logs |
| Canonical extraction repeated independently | Byte-identical; [receipt](records/reproducibility.json) |
| Canonical strict self-comparison | [PASS](records/self-comparison.json), owner exemption false |
| Negative controls | [All 19 PASS](records/negative-controls/control-receipt.json) |
| Independent selected raw metadata | [ECMA-335 signatures/constants/attribute blobs](records/canonical-raw-tables.json) |
| Draft hashes, destinations and style guards | [PASS](records/preparation-final-checks.json) |
| Actual product build, strict actual comparison and paired declaration proof | Pending root |

Because the canonical cohort has no attributes, the two attribute controls add an unexpected real canonical Flags attribute or raw constructor, using V224's retained canonical attribute metadata as an exemplar. The baseline remains the exact hash-pinned V225 canonical extraction. Other controls reject literal/name/field/type/underlying/raw-signature changes, base/interface/mapping changes, owner/raw-reference versions, missing/duplicate types, missing fields and altered scope provenance. Modified expected JSON is rejected even when both sides match. The isolated foreign-source control alone uses `--compare-source`.

Follow [the root handoff](ROOT-HANDOFF.md) for promotion and actual acceptance. No actual product source was edited, no product build/test or caller ran, no private IL was inspected, and no commit was made by this preparation. Only isolated C# metadata/proof/preparation helpers were built.

Coverage is N/A for these declarations only after root establishes zero scoped actual MethodDefs and zero scoped sequence points against the matching portable PDB. This work establishes declaration metadata only; it makes no enum behavior or broader platform-parity claim.
