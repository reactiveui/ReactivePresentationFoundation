# PresentationFramework enum declarations — V224 preparation

This is a bounded preparation for 20 missing public enum declarations physically owned by canonical Microsoft Windows Desktop 10.0.13 `PresentationFramework.dll`. The cohort has 85 public field rows: 65 named constants and 20 `value__` fields. Product promotion and actual acceptance remain **HOLD** for root.

The [explicit scope](profiles/framework-enums-v224.scope.json) selects CalendarMode, CalendarSelectionMode, the nine DataGrid enums, DatePickerFormat, FlowDocumentReaderViewingMode, GridViewColumnHeaderRole, MenuItemRole, OverflowMode, PanningMode, ScrollUnit, SelectiveScrollingOrientation and SpellingReform, all in `System.Windows.Controls`. Every type uses `System.Int32`. Only `DataGridHeadersVisibility` carries `FlagsAttribute`; its values are None=0, Column=1, Row=2, All=3. `SelectiveScrollingOrientation` is **not** marked Flags in the canonical reference. There are no duplicate-value aliases or field custom attributes. Exact literals appear in [the shape summary](records/selected-shape-summary.txt).

[ProductDraft](ProductDraft) holds the only proposed product C# files. The drafts use explicit canonical integer literals and original reference XML member documentation. The [selected XML members](records/canonical-selected-members.xml) preserve the documentation elements; the [compressed original XML](records/PresentationFramework.canonical.xml.gz) retains the complete source bytes. Their hashes and package location appear in [the receipt](records/preparation-receipt.json). No upstream source or network download was needed.

## Discovery and evidence

The independent ECMA-335 [physical inventory](inventory.json) enumerates public, including publicly visible nested, enum TypeDefs in the canonical PE. It does not follow type forwarders. [Discovery](records/discovery.json) subtracts the latest physical actual PF enum definitions and cross-checks current `src` public declarations, retaining the source paths and hashes. The canonical PE contains 95 public enum TypeDefs. The inspected actual PE has 28 public enums, including product-only types; 69 canonical types are absent. All 20 selected types are absent from both the actual PE and scanned source declarations. Existing types with different attributes were not selected. The [remaining 49 missing types](records/remaining-after-proposed-batch.json) remain outside this proposal; existing-type shape parity has not been certified.

The inspected actual PE/PDB were frozen with a [matching identity receipt](records/frozen-actual-receipt.json) and [before/after copy guard](records/actual-after-copy-check.txt). The frozen PE inventory exactly reproduces the original discovery. Compressed [PE](records/read-only-actual/PresentationFramework.dll.gz) and [PDB](records/read-only-actual/PresentationFramework.pdb.gz) copies retain those exact inspected bytes. This is missing-declaration evidence, not cohort acceptance. Root may subsequently rebuild the live output path without changing the frozen record.

The strict metadata helper retains the V201 serializer and raw signature engine. The [engine preservation receipt](records/engine-preservation.json) proves byte equality for reflection extraction, normalization/diff/owner traversal, and the complete raw `MappingReader` implementation. Validate and Compare differ only by the explicit profile label. The normal `--compare` has no owner exemption. The isolated foreign-source control is the only use of `--compare-source`.

| Check | Preparation result |
| --- | --- |
| Isolated metadata helper build | Zero warnings/errors; [log](records/metadata-final-build.log) |
| Isolated paired declaration-proof helper build | Zero warnings/errors; [log](records/proof-build.log) |
| Canonical re-extraction | Byte-identical; [receipt](records/reproducibility.json), [compressed repeat](records/canonical-repeat.json.gz) |
| Exact canonical self-comparison | PASS, no owner exemption; [record](records/self-comparison.json) |
| Negative controls | All 19 PASS; [receipt](records/negative-controls/control-receipt.json), [log](records/negative-controls.log) |
| Independent selected raw ECMA-335 tables | [Canonical field signatures/constants/attribute blobs](records/canonical-raw-tables.json) |
| Actual product build, strict acceptance, paired scoped proof | Pending root |

Both scope copies and the compiled fixed inventory are hash pinned. The canonical PE and expected JSON are also hash pinned. Controls reject changed literals/names/field and type flags, underlying types, raw signatures, Flags attributes and raw attribute constructors, base/interface contracts and mappings, owner and raw reference versions, missing/duplicate types, missing fields and changed scope provenance. Modified expected JSON rejects even when both comparison inputs match. Normal comparison rejects a foreign owner; same-name owner version changes also reject in source mode.

See [the exact root promotion recipe](ROOT-HANDOFF.md). No product source was edited, no product build/test or actual caller ran, no private IL was inspected, and no commit was made by this preparation. The only builds were isolated metadata/proof/preparation helpers.

Coverage is **N/A for these declaration-only types** once root proves zero scoped actual MethodDefs with the matching PE/PDB. No executable coverage percentage is assigned here. This work does not establish calendar, DataGrid, clipboard, text spelling, navigation, layout, rendering, selection, or other runtime behavior, full PresentationFramework API parity, full platform parity, or revised repository-wide baseline totals.
