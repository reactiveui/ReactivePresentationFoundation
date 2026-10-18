# Resource reference expression converter parity fixture

This source fixture exercises `System.Windows.Markup.ResourceReferenceExpressionConverter` through a caller compiled against the official WindowsDesktop reference assemblies and then loaded against the actual RPF assembly closure. See the [consumer guide](../../docs/resource-reference-expression-converter.md) for the conversion contract and its boundaries.

The strict product build v1777 passed with **0 warnings and 0 errors in 55.23 seconds**. The final v1813 run passed all six uninstrumented tests and the genuine SDK caller. Raw metadata matched exactly, with 175 leaf and 90 cardinality mutations rejected; whitespace control passed and all five semantic controls rejected. Four closure guard controls rejected missing, tampered, extra and duplicate manifest entries, and the restored positive passed. The v1815 five-test coverage run reached **12/12 lines and 6/6 branches**, including the static initializer and getter. The [evidence dossier](../../docs/validation/resource-reference-expression-converter-2026-10-18/README.md) describes the retained snapshot and source-only seal, accepted after root's independent extraction and verification.

The initial strict v1775 analyzer failure and v1805 runtime fixture failure remain retained. The latter exposed a global converter-name replacement in the caller's expected-message logic; the v1810 fixture correction preserves the base diagnostic expectation. Final results use the corrected genuine SDK caller.

## Inputs and isolation

Use the repository's configured .NET SDK and package infrastructure, with the exact .NET runtime **10.0.13** installed: fixture projects disable runtime roll-forward. Build the product with the repository's strict build procedure before preparing the candidate directory. The fixture does not rebuild or substitute product implementations.

`GenuineCaller/GenuineCaller.csproj` requires `OfficialReferenceDirectory` to name the physical `Microsoft.WindowsDesktop.App.Ref/10.0.13/ref/net10.0` directory. Its `RequireOfficial` target SHA-256 checks all four official assemblies before reference resolution and provides no candidate fallback:

| Assembly | Required SHA-256 |
| --- | --- |
| PresentationFramework.dll | `bc08e2cdc2396a5ba481c77184c529c201e6d234de4d7b5773241a61cf1a02a8` |
| PresentationCore.dll | `bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5` |
| WindowsBase.dll | `f1d0d54f72c01996d00c3b2705af5a43640e011b109b058430995c44c58a732c` |
| System.Xaml.dll | `84ed34ca62f1121c29d608f5907648a06150f24037b054db562f6b9ec013990f` |

Prepare a separate candidate directory containing these eight actual product/dependency files: `PresentationFramework.dll`, `PresentationCore.dll`, `WindowsBase.dll`, `RPF.WindowsBase.dll`, `RPF.Core.dll`, `System.Xaml.dll`, `ReactiveUI.Primitives.dll`, and `AngleSharp.dll`. Preserve their matching PDBs for source coverage. Seal these eight uninstrumented DLLs into `CANDIDATE-SHA256SUMS` using standard `sha256sum` lines with simple basenames. This manifest must contain exactly those eight entries, each once; do not derive expected hashes from the subsequently loaded host output.

Also retain the actual satellite directories `cs`, `de`, `es`, `fr`, `it`, `ja`, `ko`, `pl`, `pt-BR`, `ru`, `tr`, `zh-Hans`, and `zh-Hant` from the same product output. Each has both `PresentationFramework.resources.dll` and `PresentationCore.resources.dll`: all **26 satellite DLLs** are independently pinned and preserved beside both executable harness outputs. The eight-entry closure manifest guards the baseline assemblies; it does not pin satellites, so retain their separate hashes and verify them during replay.

The caller embeds all **14 retained official XML files** (neutral `Strings.resx.txt` and thirteen `Strings.<culture>.xlf` files) from the sibling `../DynamicResourceExpressionParityV1066/source/Diagnostics` directory. They are independent expectations, not candidate-generated text. When copying this fixture into a private harness, copy that sibling directory to the same relative location, retaining all 14 XML files, its provenance/license evidence, and the sibling `source/ResourceReferenceExpression.cs.txt` referenced by this fixture's `source/SHA256SUMS`. Preserve the configured central package/build inputs as well. Check `source/SHA256SUMS` from its own directory before replay; its relative dependency paths are intentional.

## Build and replay

The following commands run from the repository root. Set `official_ref`, `candidate_dir`, and `results_dir` to absolute paths for the pinned references, sealed candidate closure, and retained outputs. For a private copy, substitute its fixture path and preserve the relative shared-source layout described above.

```sh
fixture=validation/ResourceExpressionConverterParityV1759
dotnet build "$fixture/GenuineCaller/GenuineCaller.csproj" -c Release -p:OfficialReferenceDirectory="$official_ref"
dotnet build "$fixture/CallerHost/CallerHost.csproj" -c Release -p:CandidateDir="$candidate_dir"
dotnet build "$fixture/FocusedTests/FocusedTests.csproj" -c Release -p:CandidateDir="$candidate_dir"
dotnet build "$fixture/Metadata/Metadata.csproj" -c Release
```

`CandidateReferences.props` copies the baseline references and manifest into the host/test outputs. Before execution, compare those physical copies against the sealed candidate baseline and ensure the pinned satellite directories are present. Then run the unchanged genuine caller and all six uninstrumented focused tests:

```sh
dotnet "$fixture/CallerHost/bin/Release/net10.0/CallerHost.dll"
dotnet "$fixture/FocusedTests/bin/Release/net10.0/FocusedTests.dll"
```

`CallerHost` verifies the manifest before behavioral checks. Its `--guard-only` switch permits separate missing, tampered, extra-entry, and duplicate-entry manifest controls in disposable output copies; retain each expected rejection. The guard verifies all eight hashes, WPF identities, loaded assembly identities, and absolute physical locations, and prints accepted identities, hashes, and paths. The separate sixth test, `PhysicalClosureContracts.SealedPhysicalClosure`, must pass with the five behavior tests in the uninstrumented run.

The five methods in `Contracts` cover capabilities and virtual dispatch, captured key identity and fresh roundtrips, validation order and base diagnostics, localized diagnostics, and `TypeDescriptor` discovery on the **actual expression** returned by `new DynamicResourceExtension(key).ProvideValue(null)`. There are no fake expressions or copied converter implementations. These checks exercise the direct converter contract; they do not establish full XAML/BAML serialization or a new data API.

## Raw metadata comparison

`source/reference-metadata-10.0.13.json` retains the official contract, source assembly hash, and MVID. The metadata tool uses the pinned desktop and core reference directories under `/workspace/toolchains/nuget`; retain those prerequisites when replaying. The executed private metadata project targeted net11 with runtime 11.0.0-rc.2.26504.105 because SDK11's MetadataLoadContext requires net11. This changes only the metadata utility; the genuine caller and focused product tests used net10/runtime10.0.13. The archive retains both public and executed project files. Extract the actual candidate and compare its complete raw public/protected contract:

```sh
metadata="$fixture/Metadata/bin/Release/net10.0/Metadata.dll"
dotnet "$metadata" extract "$candidate_dir/PresentationFramework.dll" System.Windows.Markup.ResourceReferenceExpressionConverter > "$results_dir/candidate-metadata.json"
dotnet "$metadata" compare "$fixture/source/reference-metadata-10.0.13.json" "$results_dir/candidate-metadata.json"
```

Comparison performs exact raw equality without attribute or nullable normalization, and checks mutation rejection for every leaf and collection cardinality. Retain explicit comparator controls using `control <input.json> <output.json> <kind>` followed by `compare`: `whitespace` must pass; `protected`, `nullable`, `flags`, `parameter`, and `return` must fail. A successful normal comparison alone does not establish those explicit control results.

## Coverage scope and acceptance

Collect coverage in a separate output copy after the uninstrumented host and all six tests pass. Select only the five behavior tests:

```sh
dotnet "$fixture/FocusedTests/bin/Release/net10.0/FocusedTests.dll" --treenode-filter '/*/*/Contracts/*' --coverage --coverage-output-format cobertura --results-directory "$results_dir"
```

Coverage instrumentation changes physical assembly bytes before test entry, so the original-byte `PhysicalClosureContracts` test belongs in the uninstrumented run. Filtering it out during coverage does not replace artifact proof: independently compare all eight baseline product DLLs before and after collection, preserve the original sealed manifest, and retain the uninstrumented closure receipts. Restore or discard instrumented copies before further original-byte validation.

The coverage gate reached **100% lines and 100% branches** against the required 98% thresholds for the entire new `src/RPF.PresentationFramework/ResourceReferenceExpressionConverter.cs`, including the static resource-manager initializer, plus the whole new `ResourceKey` getter at line 39 of `ResourceReferenceExpression.cs`. `changed-lines.json` encodes this as a whole-file selection and an object range `{ "start": 39, "end": 39 }`. The executable initializer is included; the converter attribute has no executable denominator. This establishes 12/12 lines and 6/6 branches for the stated scope, without claiming coverage for the rest of the existing expression implementation. All 1,124 PDB source entries map to the retained v1790 source snapshot and six actual DLL/PDB pairs. This is snapshot-bound evidence, not an assertion of an exact Git build.
