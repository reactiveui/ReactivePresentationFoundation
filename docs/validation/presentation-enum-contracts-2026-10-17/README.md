# Presentation enum candidate validation — 2026-10-17

The root-verified composed v220 candidate passes strict metadata comparison for all **109 canonical public PresentationCore enums: 741 public field rows, comprising 632 named literals and 109 `value__` fields**. The actual paired PE/PDB declaration proof also passes. Both results describe the composed candidate, which includes the still-pending `TextDataFormat` CSV repair; they do not certify the committed baseline as fully closed.

This receipt covers two new declarations, three localization-attribute repairs and the PresentationFramework attribute qualifications needed after adding `System.Windows.Diagnostics`. Clipboard, DataFormats and Rust executable changes remain outside this declaration-only acceptance. Their required runtime and coverage verification, including the per-file 98% line/branch gate, remains pending in this record.

## Scoped changes

| Source contract | Change |
| --- | --- |
| `System.Windows.Ink.ApplicationGesture` | New `Int32` enum: 44 named constants plus `value__` = 45 public field rows; canonical sparse values include `AllGestures=0`, `NoGesture=61440` and `DoubleTap=61681` |
| `System.Windows.Automation.IsOffscreenBehavior` | New `Int32` enum: `Default=0`, `Onscreen=1`, `Offscreen=2`, `FromClip=3`, plus `value__` = 5 public field rows |
| `FlowDirection`, `TextAlignment`, `TextWrapping` | Add `[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]`; literals stay unchanged |
| Six PresentationFramework files | Qualify 17 attributes as `global::System.Diagnostics.CodeAnalysis.*` so enclosing namespace lookup cannot select `System.Windows.Diagnostics` |

Neither new enum is a flags enum or defines duplicate-value aliases. The compressed actual and canonical metadata retain every named constant, signature, owner and attribute rather than abbreviating the declaration comparison to the examples above.

The six qualification files are `CustomPopupPlacement.cs` (1), `GridLength.cs` (7), `MediaElement.cs` (4), `PasswordBox.cs` (1), `ToolTip.cs` (2) and `ToolTipService.Hover.cs` (2). Fourteen attributes are `SuppressMessage`; the remaining attributes preserve `AllowNull` and two `NotNullWhen(true)` applications. Their argument values and target declarations are unchanged. This source qualification adds no executable behavior and makes no byte-identical binary/PDB assertion.

## Recorded results and boundaries

| Check | Root-recorded result | Retained evidence |
| --- | --- | --- |
| Strict Release PresentationCore build, `net10.0` | PASS, 0 warnings / 0 errors; 27.93 seconds | `evidence/pc-build.log` |
| Strict Release PresentationFramework build, `net10.0` | PASS, 0 warnings / 0 errors; 57.99 seconds | `evidence/pf-build.log` |
| Product-source guard | All captured source paths unchanged across the composed build | `evidence/sources-before.sha256`, `evidence/sources-after-check.txt` |
| Build-input guard | All eight captured inputs unchanged | `evidence/inputs-before.sha256`, `evidence/inputs-after-check.txt` |
| Full 109-type strict metadata comparison | PASS, empty differences, `sourceDeclaredOwnerExempt: false` | `evidence/enum-comparison.json`, `evidence/enum-actual.json.gz` |
| Actual paired PE/PDB declaration proof | PASS, all 109 enums have zero scoped MethodDefs and zero scoped sequence points | `evidence/enum-declaration-proof.json.gz` |

The build used SDK `11.0.100-rc.2.26504.105` and targeted .NET 10. Canonical metadata is from WindowsDesktop reference 10.0.13. Reference inspection reads metadata without executing Microsoft implementation code. The profile is `presentation-enums-v209`, with scope SHA-256 `dcd4a4ad09be7ec095b998a4c86f8c943f7d9cb9bd0d3ac7636d539ad80443ae`.

The full strict PASS depends on `System.Windows.TextDataFormat.CommaSeparatedValue=4` and `Xaml=5`, included in this composed build. That source is physically under PresentationFramework but is linked into PresentationCore. Its source snapshot is retained explicitly as a pending composed input. This receipt does not promote that repair or the associated Clipboard/DataFormats/Rust behavior to completed runtime support. It does not refresh the dated repository-wide API baseline or establish drag/drop, gesture recognition, automation-peer behavior, rendering or native-platform parity.

Coverage is **N/A only for these 109 declaration-only enums**. The proof checks the actual PE and matching portable PDB, including their CodeView identity; zero scoped methods and sequence points supply no executable coverage percentage. This N/A conclusion does not apply to Clipboard or Rust code, or to whole PresentationFramework files whose attributes were qualified.

## Artifact identities and retention

The root's frozen actor is `artifacts/enum-csv-composed-v220/enum-proof-actor/`. Its PresentationCore MVID is `f6bb34bd-4444-4cce-b622-025118a70dcd`; the paired PDB ID is `67126d14-f509-4682-972a-bde06fcab923`.

| Original artifact | SHA-256 |
| --- | --- |
| Actual `PresentationCore.dll` | `8b1698ad658756649c28708888e7aa2733a167aa1c81e461e87d61ec60c6520c` |
| Paired `PresentationCore.pdb` | `40d340b698c44bdee637f897facf0688c80e04070521b3b954075bbd08ef0cb5` |
| Uncompressed actual metadata JSON | `294080e3647be1d43d209f6e24263a60bf09bc24f2ddd541ab55f788b3354c03` |
| Uncompressed declaration-proof JSON | `024c63ffc478480e45d8a8c45736580e4532048fd0c86716ebf2213137ce6671` |
| Uncompressed canonical metadata JSON | `a64c2bc32f0ebc93092e2d6b2a7e4f6fe8ff7158911595d39600bc037fd60349` |

`inputs/` retains the fixed scope, compressed canonical metadata, a twelve-file source snapshot and its repository-relative source hashes. The snapshot contains the two new enums, three localization repairs, six qualification files and pending TextDataFormat input. The full root source/build manifests describe the broader composed build, including unrelated inputs; this narrow source archive is not a complete build checkout. `evidence/` copies the root's existing v220 logs and guards byte for byte, and compresses JSON without altering its uncompressed bytes. No raw product binaries, `bin` trees or `obj` trees are included in this published receipt.

The metadata and proof helpers and reproduction commands remain in [the V209 audit](../../../validation/PresentationEnumCompleteAuditV209/README.md). That preparation README records the earlier failing actor; the root's v220 result retained here is the authority for this repaired composed candidate. The [presentation contract guide](../../presentation-enum-contracts.md) preserves the earlier accepted 20-type cohort separately.

`records.sha256` hashes every retained file except itself. From this directory, verify it with `sha256sum -c records.sha256`. `inputs/scoped-sources.sha256` instead uses original repository-relative paths and verifies live source bytes when run from the repository root; these bytes matched the root build's source manifest when this receipt was curated. The docs-only curation ran no product build, test or validation harness and did not alter product sources.
