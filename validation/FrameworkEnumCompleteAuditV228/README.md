# Complete PresentationFramework enum audit — V228

The canonical Windows Desktop reference 10.0.13 PresentationFramework owns **95 public enum TypeDefs, 508 public field rows, 413 named literals and 95 value__ storage fields**. Independent ECMA-335 discovery reproduces V224 exactly, including publicly visible nested types and excluding forwarders. All 95 are included in the immutable scope and compiled inventory. Canonical metadata, exact raw field signatures/constants/attribute blobs, and a compact shape summary are retained in `records`.

The historical frozen V224 actual actor **fails**: 26 scoped types are present, 69 are missing, 21 present types compare exactly and five need repairs. The audit comparison records an outcome for every one of the 95 types and every differing metadata path. This is historical actor evidence; later product builds require fresh extraction and strict comparison.

| Existing type | Canonical repair |
| --- | --- |
| System.Windows.Controls.Orientation | Add Localizability(None, Readability = Unreadable) |
| System.Windows.Controls.Primitives.PlacementMode | Add the same attribute; AbsolutePoint must equal 5 and Mouse must equal 7 |
| System.Windows.HorizontalAlignment | Add the same attribute |
| System.Windows.VerticalAlignment | Add the same attribute |
| System.Windows.ShutdownMode | Change underlying storage from Int32 to Byte |

`ProductRepairDraft` contains the five unapplied patches and reviewable source drafts. Their original source, patch and draft hashes are pinned in `records/product-repair-drafts.json`. Root owns application, actual product builds, tests, strict acceptance and commits. The 69 missing declarations are exactly partitioned by the V224/V225/V226/V227 scopes (20/20/20/9); the complete audit does not narrow itself to those cohorts. Root may have promoted them since this historical actor was built.

**External consumers must be recompiled after these repairs.** PlacementMode changes two public enum numeric constants, which C# consumers may embed in compiled code. ShutdownMode changes its public underlying storage type and binary contract. Retaining an old consumer binary cannot establish compatibility with the repaired declarations. These are intentional corrections to canonical metadata; no application shutdown, popup placement or layout runtime behavior is certified here.

The V224 reflection serializer, nullable/custom-attribute extraction, normalization/diff/owner traversal, inherited enum interface mappings and complete raw MappingReader/SignatureProvider are preserved byte for byte in three audited regions. Strict Validate and Compare differ only by the explicit profile label. Owner/reference identity, type and field flags, storage types, constants, raw signatures, attributes and constructors remain strict. Canonical extraction is byte reproducible, self-comparison passes, and all 19 inherited negative controls pass. The separate audit-mode controls prove that neither partial nor complete audit output can pass final comparison and that malformed subset/missing partitions and owner/provenance changes reject.

`--audit-extract` emits a separate audit-only format using physical candidate TypeDefs. `--audit-compare` reports every scoped type, returns failure for missing or differing declarations, and never reports final acceptance. Even an exact complete canonical audit says AUDIT_COMPLETE_REQUIRES_STRICT_COMPARE. Normal strict extraction/comparison retains all completeness and ownership checks.

The paired proof requires all 95 actual TypeDefs, zero owned MethodDefs, zero sequence points owned by those MethodDefs and a matching portable PDB CodeView GUID/stamp/age. N/A is emitted only on a passing proof; otherwise the proof fails or reports UNPROVEN. Source document paths are provenance and are not a substitute for method ownership. This establishes declaration-only coverage N/A, with no executable coverage percentage or runtime feature claim.

Only isolated C# metadata/preparation/proof helpers were built by this worker. No actual source was edited, no actual product build/test ran, no private IL was inspected and no new actual DLL/PDB was copied. The old V224 frozen pair is read in place and hash checked. See `ROOT-HANDOFF.md` for exact commands.
