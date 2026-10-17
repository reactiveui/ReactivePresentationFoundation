# Complete PresentationCore enum audit — V209 preparation

This scope covers every public enum TypeDef physically owned by canonical Windows Desktop reference `PresentationCore.dll` 10.0.13: **109 types, 741 public field rows, 632 named literals and 109 `value__` fields**. This inventory excludes enums owned by other assemblies. It is not a claim about the full platform API or runtime behavior.

The actual retained v206 actor **fails** the complete audit. It has 107 scoped enums and 690 field rows. Two declarations are absent: `System.Windows.Ink.ApplicationGesture` (45 rows) and `System.Windows.Automation.IsOffscreenBehavior` (5 rows). Four existing declarations also differ:

| Type | Required canonical repair |
| --- | --- |
| `System.Windows.FlowDirection` | Add `Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)` |
| `System.Windows.TextAlignment` | Add the same canonical attribute |
| `System.Windows.TextWrapping` | Add the same canonical attribute |
| `System.Windows.TextDataFormat` | Add `CommaSeparatedValue = 4`; correct `Xaml` from 4 to 5 |

The other 103 present declarations compare exactly, including owner identity, inherited enum interfaces and mappings, underlying types, literals and aliases, raw signatures, custom attributes, attribute constructors and blobs. Every expected type has a result and every differing metadata path is retained in `records/actual-v206-audit-comparison.json`. Canonical attribute arguments and old/new field values appear in `records/existing-shape-details.txt`.

`ProductDraft` contains the two missing declarations generated from canonical metadata and the reference package's XML documentation. Both use `Int32`, with no type or field custom attributes and no duplicate-value aliases. The draft XML is copied faithfully, including an upstream enum summary's parameter reference; strict product documentation builds may require replacing that tag with a code tag while preserving its wording. Drafts are excluded from the helper build. No product source, product build, executable behavior, private IL, or test execution is part of this preparation.

The canonical physical inventory is independently re-read from ECMA-335 tables and agrees with V201. `records/engine-preservation.json` proves three inherited engine sections byte-identical; Validate and Compare differ only by the explicit profile label. The two scope files and compiled fixed inventory are hash pinned. Canonical re-extraction is byte-identical; the repeated JSON is retained compressed. The normal comparison does not exempt actual owner identities. Negative controls retain the inherited strict hash, inventory, owner, attribute, literal, signature and interface boundaries.

`--audit-extract` is explicitly partial and emits a different format. `--audit-compare` reports every present type without claiming acceptance. Normal `--compare` rejects audit output, as retained in `records/audit-final-rejection.stderr`. There is no change to final validation or expected metadata to conceal genuine differences.

Build and reproduce from the repository root:

```sh
/workspace/toolchains/dotnet/dotnet build validation/PresentationEnumCompleteAuditV209/Metadata.csproj -c Release
/workspace/toolchains/dotnet/dotnet validation/PresentationEnumCompleteAuditV209/bin/Release/net10.0/Metadata.dll --profile presentation-enums-v209 > /absolute/output/canonical-repeat.json
/workspace/toolchains/dotnet/dotnet validation/PresentationEnumCompleteAuditV209/bin/Release/net10.0/Metadata.dll --profile presentation-enums-v209 --audit-extract artifacts/next-enums-composed-v206/actor/PresentationCore.dll > /absolute/output/audit.json
/workspace/toolchains/dotnet/dotnet validation/PresentationEnumCompleteAuditV209/bin/Release/net10.0/Metadata.dll --profile presentation-enums-v209 --audit-compare validation/PresentationEnumCompleteAuditV209/records/canonical-presentation-enums-v209.json /absolute/output/audit.json > /absolute/output/audit-comparison.json
```

After all repairs, root must build the actual product, retain matching PE/PDB and source/build-input hashes, then run the strict commands:

```sh
/workspace/toolchains/dotnet/dotnet validation/PresentationEnumCompleteAuditV209/bin/Release/net10.0/Metadata.dll --profile presentation-enums-v209 /absolute/actor/PresentationCore.dll > /absolute/output/actual.json
/workspace/toolchains/dotnet/dotnet validation/PresentationEnumCompleteAuditV209/bin/Release/net10.0/Metadata.dll --profile presentation-enums-v209 --compare validation/PresentationEnumCompleteAuditV209/records/canonical-presentation-enums-v209.json /absolute/output/actual.json > /absolute/output/comparison.json
/workspace/toolchains/dotnet/dotnet build validation/PresentationEnumCompleteAuditV209/DeclarationProof/Proof.csproj -c Release
/workspace/toolchains/dotnet/dotnet validation/PresentationEnumCompleteAuditV209/DeclarationProof/bin/Release/net10.0/Proof.dll /absolute/actor/PresentationCore.dll validation/PresentationEnumCompleteAuditV209/profiles/presentation-enums-v209.scope.json > /absolute/output/declaration-proof.json
```

The paired declaration proof requires all 109 actual TypeDefs, zero owned MethodDefs and zero sequence points owned by those MethodDefs. It checks portable PDB identity against PE CodeView GUID, stamp and age 1. Source-document paths are provenance only; empty document matches stay empty. This establishes coverage **N/A for these declaration-only enums**, not an executable coverage percentage or runtime feature support. The proof has been built but awaits root's repaired actual PE/PDB.
