# PresentationFramework enum contracts — V226 preparation

Preparation is complete for exactly zero-based entries **20 through 39 inclusive** of V224's frozen 49-type missing inventory. Root owns promotion and actual acceptance. The [scope](profiles/framework-enums-v226.scope.json) contains 20 physical public enum TypeDefs, 121 field rows, and 101 named constants. The [selection receipt](records/preparation-receipt.json) pins the frozen selection, canonical inputs, source hashes, and exact destinations.

The cohort is VirtualizationMode, BindingStatus, WritingProgressChangeLevel, TextPointerContext, FigureHorizontalAnchor, FigureVerticalAnchor, InheritanceBehavior, KeyboardNavigationMode, LineStackingStrategy, XamlWriterState, MessageBoxButton, MessageBoxImage, MessageBoxOptions, MessageBoxResult, JournalEntryPosition, JournalOwnership, NavigationUIVisibility, PowerLineStatus, ReasonSessionEnding, and ResizeMode. The physical owner is canonical Microsoft Windows Desktop 10.0.13 `PresentationFramework.dll`; namespaces and product directories follow each canonical identity.

`ReasonSessionEnding` requires **byte** storage; the other 19 require int. `MessageBoxOptions` has `FlagsAttribute`. `ResizeMode` has `Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)`. MessageBoxImage preserves aliases Error/Hand/Stop=16, Exclamation/Warning=48, and Asterisk/Information=64. Exact constants and attributes appear in the [shape summary](records/selected-shape-summary.txt) and [independent raw table evidence](records/canonical-raw-tables.json).

[ProductDraft](ProductDraft) contains the proposed source declarations with standard MIT headers and documentation for every public member. Canonical XML summary wording is retained with whitespace wrapping; canonical cref names are represented as `<c>` text to avoid unresolved references to APIs outside the cohort. Original selected XML elements remain in [canonical-selected-members.xml](records/canonical-selected-members.xml), and the exact full upstream XML is retained compressed. Every draft line is at most 193 characters. Narrow conditional `SuppressMessage` attributes preserve canonical numeric aliases and byte storage without adding emitted metadata in normal builds.

The independent [physical inventory](inventory.json) reads ECMA-335 TypeDefs directly, includes publicly visible nested definitions, and never follows forwarders. The [discovery](records/discovery.json) inspected 95 canonical public enum definitions and 28 public enum definitions in the then-current actual artifact, with all selected definitions absent. The supplemental [all-visibility source audit](records/source-declaration-audit.json) scanned 1,039 `src` C# files and found no selected declarations. Source snapshots include file hashes. These are preparation snapshots; root must recheck absence if other sources change before promotion.

The V224 reflection serializer, nullability extraction, recursive normalization/diff/owner traversal, and raw `MappingReader` remain byte-identical, as established by [engine preservation](records/engine-preservation.json). Validate and Compare differ only in profile labels. The scope and canonical JSON are hash-pinned; actual comparisons have no owner exemption.

| Preparation check | Result |
| --- | --- |
| Isolated metadata helper build | Zero warnings/errors |
| Isolated paired PE/PDB proof helper build | Zero warnings/errors |
| Repeated canonical extraction | Byte-identical |
| Strict canonical comparison | PASS; sourceDeclaredOwnerExempt=false |
| Negative controls | All 19 PASS |
| Source declaration and line-length audit | PASS |
| Actual promotion/build/strict comparison/paired declaration proof | Pending root |

Controls reject changed literals, names, field/type flags, underlying and raw field types, Flags/custom-attribute constructor metadata, base/interface contracts and mappings, raw AssemblyRef/owner versions, missing/duplicate rows, missing fields, scope provenance, and foreign actual owners. Modified expected JSON rejects even when compared to itself. `--compare-source` is used only in the isolated foreign-owner control.

See [ROOT-HANDOFF.md](ROOT-HANDOFF.md) for the promotion and acceptance recipe. This preparation edited no product source, built no product, executed no actual caller, inspected no private IL, and made no commit. Only isolated C# metadata/proof/preparation helpers were built. No actual PE/PDB was copied into this folder. Actual missing-declaration provenance is metadata-only.

Coverage is N/A for the scoped declarations only after root establishes zero actual scoped MethodDefs and zero sequence points with a matching portable PDB. These declarations establish no runtime behavior or full framework parity.
