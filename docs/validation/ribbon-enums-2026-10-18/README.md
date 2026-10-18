# Ribbon enum validation — 18 October 2026

## Scope and actual results

This dossier covers `System.Windows.Controls.Ribbon.RibbonApplicationMenuItemLevel`, `RibbonImageSize`, and `RibbonSplitButtonLabelPosition` in the live `RPF.Ribbon` product sources. It retains root-produced evidence; the documentation author performed only file inspection and copying.

| Check | Actual result | Retained evidence |
| --- | --- | --- |
| Release owner build | PASS for net8.0, net9.0, net10.0, net11.0; exit 0; 0 warnings, 0 errors | [Receipt](build/receipt.json), [stdout](build/stdout.log), [stderr](build/stderr.log) |
| Each enum versus genuine WPF 10.0.13 reference | 3/3 PASS; complete contract equality | Per-type `metadata/*/reference-comparison.json` |
| Each enum versus genuine WPF 10.0.13 runtime | 3/3 PASS; complete contract equality | Per-type `metadata/*/runtime-comparison.json` |
| Executable coverage for these declarations | N/A: each extracted enum has 0 declared methods and 0 executable bodies | Per-type `metadata/*/candidate.json`, `proof` |

The build receipt records the exact command and tool hash. The build used repository configuration and emitted all four target frameworks with no warnings or errors. The metadata candidate is the net10.0 output, SHA-256 `7239135ba3c0558b2f49e37026edf4c9952ad8075800f1fd2a008ab40aeabcc3`. No claim of four-framework metadata equality is made.

## Exact comparison evidence

Each directory below contains five unmodified JSON files: candidate, genuine reference, genuine runtime, reference comparison, and runtime comparison.

- [RibbonApplicationMenuItemLevel](metadata/RibbonApplicationMenuItemLevel/candidate.json)
- [RibbonImageSize](metadata/RibbonImageSize/candidate.json)
- [RibbonSplitButtonLabelPosition](metadata/RibbonSplitButtonLabelPosition/candidate.json)

All six comparison records have `passed: true` and `rawEqual: true`. The complete `contract` object is compared without normalization, including owner assembly identity, public key/token, type flags, underlying/base types, interfaces, attributes and their raw blobs, field flags/types/modifiers, and constant types/blobs. Provenance and proof fields are retained separately from the compared contract.

Genuine reference owner SHA-256: `42a2ea8057eb03957bdc53fb12f9824a2570c55dbcf6111f37fb7dc4bbfab448`. Genuine runtime owner SHA-256: `985fe06a61b1736170d66f8ac1fea06733bd621ec9631194268ead660a23a611`. Each extraction records its source path, hash, MVID, and pinned Core.Ref package identity.

The [gate source](tool/Program.cs) and [project](tool/EnumMetadataGate.csproj) are retained as used after the root WindowsBase resolver correction. The [tool notes](tool/README.md) describe its interface; their enum-only candidate suggestion does not apply to this existing Ribbon owner. Actual extractions set `enumOnlyAssembly: false`: the candidate owner contains 26 unrelated method definitions and executable bodies. The proof is per enum, not an assertion that the whole assembly has no executable code. Each of the three selected enum types has zero methods and bodies; executable line and branch denominators for these declarations are zero, so coverage is N/A.

Extraction uses PE metadata and MetadataLoadContext with SHA-pinned owner bytes and verified Microsoft.NETCore.App.Ref 10.0.13 bytes. It does not execute owner code or instantiate attributes. Inspection of a genuine runtime DLL is not runtime execution, a Windows control test, or a behavioral comparison.

## Source provenance and licensing

The original source is pinned to genuine WPF 10.0.13 commit `wpf-4726a1a94599e1c2aa090f5326e2ca930f016c7d`, retained archive SHA-256 `468c6d66698d00c1e7fbb42c777cfb3c2f6d9af59c4742a4c6fe6ea4d151ecac`. Each source originates under `src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/` with its matching type filename.

[Original sources](original/) retain the unmodified three upstream files and [full .NET Foundation MIT license](original/DOTNET-WPF-LICENSE.txt). [Product snapshots](product/) retain the corresponding live product declarations. Product adaptations select the framework namespace, use file-scoped namespaces and explicit member values, retain upstream license notices, and add repository headers and documentation. The `Int32` backing type is implicit in product source and verified in emitted metadata. Original conditional namespace selection is preserved in the original snapshots.

[SHA256SUMS](SHA256SUMS) records every retained evidence file and snapshot. It does not claim reproducible artifact equality beyond the recorded inputs and results.

## Limits

These results validate the three enum contracts and compilation of their owner. They do not validate Ribbon controls, rendering, Windows interaction, image selection, or label layout. No behavioral test or executable coverage run is claimed for these declarations. No signing, packaging, publication, or whole-owner API-completeness claim follows from this dossier.
