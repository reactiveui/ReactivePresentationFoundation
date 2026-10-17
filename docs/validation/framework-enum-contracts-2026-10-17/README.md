# PresentationFramework enum validation — 2026-10-17

The root's composed **v231 actual PresentationFramework actor passes strict metadata comparison for all 95 canonical public enums: 508 public field rows, comprising 413 named literals and 95 `value__` storage fields**. Every type has the canonical owner; `sourceDeclaredOwnerExempt` is false and the differences list is empty. The actual paired PE/PDB declaration proof also passes. This is complete coverage of that assembly's public enum declaration scope, not whole WPF API or runtime parity.

The change adds 69 enums and repairs five existing enums. The added declarations contain 366 public field rows: 297 named literals and 69 storage fields. The previous frozen actor contained 26 of the 95 types; 21 already matched and five required repairs. The historical failing audit remains historical; the fresh v231 extraction retained here is the actual acceptance evidence.

## Changes and migration

| Change | Canonical contract |
| --- | --- |
| V224: 20 new enums | 85 public field rows / 65 named literals; calendar, data-grid and control declarations |
| V225: 20 new enums | 111 rows / 91 literals; annotations, controls and framework declarations |
| V226: 20 new enums | 121 rows / 101 literals; document, navigation, message-box and framework declarations |
| V227: nine new enums | 49 rows / 40 literals; shell and window declarations |
| `Orientation`, `HorizontalAlignment`, `VerticalAlignment`, `PlacementMode` | Add canonical `Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)` |
| `PlacementMode` | Correct `AbsolutePoint=5` and `Mouse=7` |
| `ShutdownMode` | Correct underlying storage from `System.Int32` to `System.Byte`; named values remain `OnLastWindowClose=0`, `OnMainWindowClose=1`, `OnExplicitShutdown=2` |

**Recompile external consumers.** Previously compiled RPF consumers may embed `PlacementMode.Mouse` as 5 and `PlacementMode.AbsolutePoint` as 7. Canonical declarations now interpret 5 as `AbsolutePoint` and 7 as `Mouse`. Rebuilding consumers against the corrected declarations updates embedded constants. Persisted numeric data needs an application migration based on the originating contract and intended meaning; recompilation does not rewrite stored data. There is no automatic alias or safe universal numeric conversion for mixed old and canonical data.

`ShutdownMode` changes its binary storage contract and can affect ABI, reflection, serialization and marshalling assumptions. Recompile consumers and review code or persisted formats that assumed `Int32` storage. The declaration comparison does not certify external binary compatibility or shutdown execution behavior.

The fixed per-cohort scopes and `inputs/new-69-types.json` list every added type and row count. Full compressed actual/canonical metadata retain every literal, alias, underlying type, attribute, signature and owner. For example, `ReasonSessionEnding` uses byte storage; `MessageBoxImage` preserves `Error/Hand/Stop=16`, `Exclamation/Warning=48` and `Asterisk/Information=64`; `MessageBoxOptions` and `NonClientFrameEdges` carry Flags. The source archive contains the actual promoted source bytes, including final documentation/style repairs, rather than preparation drafts.

## Recorded results

| Check | Result | Retained evidence |
| --- | --- | --- |
| Strict Release PresentationFramework build, `net10.0` | PASS, zero warnings/errors, 49.25 seconds | `evidence/build.log` |
| Product-source and build-input guards | PASS, captured inputs unchanged across the build | `evidence/{sources,inputs}-before.sha256` and corresponding `-after-check.txt` |
| Frozen actor guard | PASS, actual DLL/PDB and captured closure unchanged | `evidence/actor-before.sha256`, `evidence/actor-after-check.txt` |
| Four actual cohort comparisons | PASS, no differences or actual-owner exemption | `evidence/metadata-comparison-224.json` through `-227.json` |
| Full 95-enum actual strict comparison | PASS, no differences or actual-owner exemption | `evidence/metadata-comparison-95.json`, `evidence/metadata-actual-95.json.gz` |
| Actual paired PE/PDB proof | PASS, all 95 scoped types present, zero owned MethodDefs and zero owned sequence points | `evidence/declaration-proof-95.json.gz` |
| Independent canonical repeat and self-comparison | Byte-identical canonical extraction; strict self-comparison PASS | `evidence/reproducibility.json`, `evidence/self-comparison.json` |
| Helper controls | 19 negative controls PASS; 11 separate audit/final-comparison separation controls PASS | `evidence/negative-controls.json`, `evidence/audit-separation-controls.json` |

The product build used SDK `11.0.100-rc.2.26504.105` and targeted .NET 10. This receipt makes no four-framework build claim. Canonical reference metadata comes from WindowsDesktop 10.0.13 and was inspected without executing Microsoft implementation code. The full profile is `framework-enums-v228`, with scope SHA-256 `41c60607ba40978d94d86132f3ebeca9e870f52b07237c11931554a976952a94`.

Coverage is **N/A only for these 95 declaration-only enums**. The proof reads the actual PE and matching portable PDB and checks CodeView GUID, stamp and age 1. Zero owned methods and sequence points do not supply a 100% runtime coverage result or a coverage percentage for the assembly. Internal consumer-closure builds and relevant runtime regressions remain pending in this receipt, as does full package closure. Enum availability alone establishes no drag/drop UI delivery, popup placement, window shutdown, message-box, shell, navigation or control runtime implementation. No dated repository-wide API baseline totals are inferred or refreshed.

## Actor identity and retained inputs

The frozen actor is `artifacts/framework-enums-v231/actor/`. Its PresentationFramework MVID is `b1552de4-64d4-486e-882f-522a9d618bdc` and matching PDB ID is `550d0253-c7a7-4b95-9bdc-57375fad22f4`.

| Original artifact | SHA-256 |
| --- | --- |
| Actual `PresentationFramework.dll` | `3284a6369f1e30d117fa59221a7242fcc29793da84cbd5d5a51908c20ef0e9e2` |
| Paired `PresentationFramework.pdb` | `ca27ac817a78fcdb35e94bc6ea64e351e6fa79b5285880a51e28f5602f51a7ad` |
| Uncompressed full actual metadata | `77ec9a496691ee34e6cbf379dd3aa075e4206da38979c4e6ee4e139f8826b553` |
| Uncompressed full declaration proof | `92cbc083bbed3967202544f0539e7d1215f1cd5d3332c5cd72ae4f4181abe27f` |
| Uncompressed canonical metadata | `4f297829033497c71bc59192439956a23d0025db1e3fa72f9f885f212778b51b` |

`inputs/scoped-sources.tar.gz` deterministically archives 74 actual source files: the 69 added declarations plus five repaired declarations. Paths are selected from the actual full proof's source documents using the four fixed new-enum scopes plus the five repair identities. Every archived source hash was checked against the root's pre-build source manifest; `evidence/scoped-source-manifest-check.txt` records the result. This is a narrow source snapshot, not a complete build checkout. The broader root manifests identify the composed build and frozen actor closure.

Actual metadata and proofs for all four cohorts and the full scope, plus canonical metadata, are compressed with `gzip -n` without changing their uncompressed bytes. Root logs and guards are copied byte for byte. No raw DLL/PDB, `bin` or `obj` trees, preparation drafts or multi-megabyte uncompressed metadata copies are published in this receipt.

The [V228 audit](../../../validation/FrameworkEnumCompleteAuditV228/README.md) and its [root handoff](../../../validation/FrameworkEnumCompleteAuditV228/ROOT-HANDOFF.md) retain helper implementation, fixed inventories and reproduction commands. Its old failing actor and unapplied preparation descriptions do not override this later v231 actual result. The [consumer guide](../../presentation-enum-contracts.md) keeps the earlier PresentationCore cohorts and scope boundaries distinct.

From this directory, `sha256sum -c records.sha256` verifies every retained file except the manifest itself. From the repository root, `sha256sum -c docs/validation/framework-enum-contracts-2026-10-17/inputs/scoped-sources.sha256` verifies live source bytes against this snapshot. This docs-only curation ran no product build, test or validation harness and changed no product source.
