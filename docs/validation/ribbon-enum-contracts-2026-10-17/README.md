# Ribbon enum contracts — 2026-10-17

The actual Ribbon product passes the strict Release `net10.0` build, complete raw reference metadata comparison, and all three isolated genuine-reference caller replays on .NET 10.0.13. This acceptance covers three declaration-only enum contracts.

| Contract | Public literals | Raw metadata leaf mutations rejected |
| --- | ---: | ---: |
| `System.Windows.Controls.KeyTipHorizontalPlacement` | 9, values 0–8 | 78 |
| `System.Windows.Controls.KeyTipVerticalPlacement` | 9, values 0–8 | 78 |
| `System.Windows.Controls.Ribbon.RibbonDismissPopupMode` | 2, values 0–1 | 29 |

Each contract is a public `System.Int32` enum without custom attributes or declared executable methods. Reference metadata comes from Microsoft.WindowsDesktop.App.Ref 10.0.13. Raw equality includes the complete declared public/protected shape, type and field flags, every literal name/type/value, `value__`, attributes, interfaces, constructors, methods, properties, events and nested types. Nullable normalization cannot make a raw mismatch pass. All 185 independent metadata leaf mutations were rejected.

## Product and source identity

The successful strict Ribbon build recorded zero warnings and zero errors in 4.43 seconds (`proof/ribbon-v1730-strict.log`). The earlier failed build is retained as `proof/ribbon-v1729-strict.log`: explicitly writing the default `int` enum base triggered SST1177. Removing that redundant annotation preserves the canonical underlying type and allowed the strict build to pass. No replacement enum assembly was built for these checks.

The actual actor `/tmp/recovery-v1731-actor` contains seven product DLL/PDB pairs plus the physical `ReactiveUI.Primitives.dll` and `AngleSharp.dll` dependencies. The six pre-existing core pairs match v1701 byte for byte; Ribbon is the newly built product. The seven-module paired PE/PDB review passes with 1,128 source documents verified against `/tmp/recovery-v1731-sources`. The receipt records CodeView/PDB identity, hashes, source origins and document hashes. The complete source snapshot is retained once under `sources/final`; the numbered duplicate PDB-review source copies are omitted. `mappedSnapshotPath` and document hashes identify their retained counterparts.

The candidate keeps assembly identity `System.Windows.Controls.Ribbon, Version=10.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089`. Identity compatibility and public signing are not a claim that a Microsoft private-key signature was produced.

## Caller scope and coverage

The public fixtures are [horizontal](../../../validation/KeyTipHorizontalPlacementParityV1717/README.md), [vertical](../../../validation/KeyTipVerticalPlacementParityV1718/README.md) and [dismiss mode](../../../validation/RibbonDismissPopupModeParityV1719/README.md). Each GenuineCaller compiles against the genuine desktop reference assembly; the unchanged resulting caller is replayed against the actual nine-assembly product closure. Each final host requires `candidateDir manifestPath [genuineCallerPath]`, checks every physical closure hash against `closure-nine.sha256` before loading actor assemblies, and loads the genuine caller and exact candidate paths in an isolated AssemblyLoadContext. Only the runtime BCL is shared; default-context product fallback is rejected. Private build props/targets and caller source are retained alongside the public source fixtures.

The caller contract covers all 9/9/2 literals and values, names, parsing (including numeric and case-insensitive inputs), reflection identity, underlying type, attributes, zero declared methods/constructors, and selected undefined signed Int32 values. Selected undefined values do not exhaust the entire Int32 domain. Final `*-isolated-replay/receipt.json` receipts record exit code 0, no timeout and no error for all three callers. Their stdout records all nine closure hashes and successful enum assertions. `root-runtime-review.txt` and `actor-after-verification.log` record the root review and unchanged frozen actor bytes.

All nine one-at-a-time closure-manifest hash mutations were rejected before actor loading with the expected SHA-256 mismatch and root process exit code 134. These negative-case receipts are retained under `results1731/negative-closure` in the archive.

Executable line/branch coverage is **N/A** for these three enum declarations: they contain no executable methods. Zero declared executable members and the complete literal field lists are corroborated by actual metadata. This is not a 100% coverage claim, and no coverage waiver extends to owners or consumers. Keyboard key tips, placement execution, popup producers, mouse hit testing and popup dismissal behavior remain outside this declaration contract.

## Retention and verification

The root-only seal script produced the accepted `evidence.tar.gz` with source/configuration fixtures, the linked shared metadata extractor, the source closure, PDB-review ledger, strict build logs (including the initial failure), raw canonical/candidate/comparison JSON, and final replay receipts/logs. Actor, runner, reference and executed-tool hashes identify original executable inputs without retaining DLL/PDB/native payloads or Microsoft implementation bodies. The actual prebuilt v1383 metadata executable is pinned separately from this fixture's metadata source.

The source-only archive is independently verified: the outer `SHA256SUMS`, every retained inner file hash after extraction, live actor, runner, executed-tool and reference hashes, and the source/PE/PDB review comparison all passed. Root verification receipts are `/tmp/ribbon-v1746-independent-inner.log`, `/tmp/ribbon-v1746-independent-live.log` and `/tmp/ribbon-v1746-independent-outer.log`. Temporary staging and extraction directories were deleted after verification. Reproduction requires the pinned official reference packs, toolchain and actor inputs; this source-only archive is evidence and source retention, not an executable redistributable. This documentation curation runs no build, test, replay or seal itself.

## Retained intermediate outcomes

The first horizontal default-context replay passed. The first vertical default-context replay exited 134 because the initial host could not resolve the physical closure correctly. These `*-replay` receipts remain historical evidence; final acceptance uses only the three `*-isolated-replay` receipts. No old dismiss replay receipt is present or claimed. The final shared isolated host was copied into each public/private fixture and rebuilt with zero warnings/errors (`proof/ribbon-v1743-*-host-build.log`).

The initial dismiss caller build (`proof/ribbon-v1733-RibbonDismissPopupModeParityV1719-caller-build.log`) reported MSB3277. Correcting the private `Directory.Build.targets` resolved the reference conflict; the v1736 caller and host rebuild logs record zero warnings/errors. The final v1743 host rebuild supersedes that intermediate host. The fixture snapshots retain the actual final configurations, while all these original logs preserve the build history.
