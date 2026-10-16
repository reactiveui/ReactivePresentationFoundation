# XAML set-handler attribute validation

This fixture validates the constructor/getter storage and reflection contracts of `XamlSetMarkupExtensionAttribute` and `XamlSetTypeConverterAttribute`. See [the contract documentation](../../docs/xaml-set-attributes.md) for scope and limitations. It makes no parser or handler-dispatch implementation claim.

## Retained evidence

`records/reference-metadata.json` and `reference-shape.json` describe the genuine WindowsDesktop 10.0.13 reference, including raw AttributeUsage and effective NRT metadata. `records/oracle-runtime-10.0.12.json`, `oracle-rows.json`, and `oracle-provenance.sha256` retain the genuine 10.0.12 managed oracle observations and input hashes. The caller was compiled against the genuine 10.0.13 reference and then executed unchanged against both targets with `COMPlus_ReadyToRun=0` on Linux. Its SHA-256 is `67ae0aea6c858e19ee38c250f087172e13c855fbd9c47cee0658a65e4775c1a1`.

`records/product/` is the actual composed-product proof. Its metadata and runtime comparison diffs are empty. `proof.json`, `provenance.sha256`, and the before/after manifests identify the captured product, caller, source, test copies, and coverage. The root coordinated strict Release/net10.0 build completed with zero warnings/errors in 6.02 seconds, including the separate XAML name attributes. Its frozen-source manifests are under `artifacts/xaml-attributes-composed-v3/`.

| Captured artifact | SHA-256 |
| --- | --- |
| Product System.Xaml.dll | `b6509d046a6b5a8c97a07905d230691cc5f19aa8a69b320791c58744d854fb20` |
| Matching System.Xaml.pdb | `bd68bafceadb0b31cac06f44760fd8de220df9307785f51792f6efdf2098a9a0` |

The product DLL/PDB were copied to `artifacts/xaml-set-attributes/product-snapshot/`. Snapshot hashes were checked before and after validation, and focused-test copies were compared byte-for-byte and checked unchanged after coverage. These historical hashes describe that snapshot; a fresh build need not reproduce its bytes.

`records/product/coverage/` retains the compressed Cobertura report, TUnit report, and gate receipt. Both focused tests passed. The gate selects both product source files in full: 4/4 executable lines, 0/0 branches (N/A), satisfying the 98% minimum. Full assembly line coverage is 1.1%. The root independently reran the two tests and coverage gate.

`SourceModule` and the `records/isolated-*` files are earlier strict source-linked evidence, not the composed product. Their DLL/PDB hashes are respectively `abb14c9446d429c09c430926f5bb5239ba7bd634bf3e9d845c3c2473c637e19c` and `9be52a165a129f62e4816ee25d8964fff132a03cb088533b5c55a2f374c5dc67`. Keep this provenance separate from `records/product/`.

## Fresh focused run

Run from the repository root after building the actual product with a matching PDB. Set `product` to an absolute directory containing that pair. These commands write a unique evidence directory and do not overwrite retained records or historical snapshots. `SettingsAssemblyPath` must be explicit: its default selects the isolated SourceModule.

```sh
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
product=/absolute/path/to/fresh/product
run_dir=$(mktemp -d /workspace/ReactivePresentationFoundation/artifacts/xaml-set-fresh.XXXXXX)
mkdir "$run_dir/product"
cp "$product/System.Xaml.dll" "$product/System.Xaml.pdb" "$run_dir/product/"
sha256sum "$run_dir/product/System.Xaml.dll" "$run_dir/product/System.Xaml.pdb" > "$run_dir/snapshot-before.sha256"
dotnet run --project validation/XamlSetAttributes/FocusedTests/FocusedTests.csproj -c Release \
  -p:SettingsAssemblyPath="$run_dir/product/System.Xaml.dll" -- \
  --coverage --coverage-output-format cobertura \
  --coverage-output coverage.cobertura.xml --results-directory "$run_dir/coverage"
cmp "$run_dir/product/System.Xaml.dll" validation/XamlSetAttributes/FocusedTests/bin/Release/net10.0/System.Xaml.dll
cmp "$run_dir/product/System.Xaml.pdb" validation/XamlSetAttributes/FocusedTests/bin/Release/net10.0/System.Xaml.pdb
sha256sum -c "$run_dir/snapshot-before.sha256"
dotnet run --project validation/ChangedCodeCoverage -- \
  --source-root /workspace/ReactivePresentationFoundation \
  --report "$run_dir/coverage/coverage.cobertura.xml" --receipt "$run_dir/receipt.json" \
  --file src/RPF.System.Xaml/Markup/XamlSetMarkupExtensionAttribute.cs \
  --file src/RPF.System.Xaml/Markup/XamlSetTypeConverterAttribute.cs
```

The probe accepts `TARGET_SYSTEM_XAML OUTPUT_JSON`; use distinct fresh output files for oracle and candidate, and compare their `rows` arrays rather than assembly paths/hashes. Preserve the original genuine-reference-compiled caller and verify its hash before and after both executions. The metadata reader accepts `WPF_REFERENCE_DIRECTORY CORE_REFERENCE_DIRECTORY MLC_LIBRARY NEW_OUTPUT [CANDIDATE_SYSTEM_XAML]`; its output must not already exist. Fresh observations supplement the retained evidence rather than replacing it.
