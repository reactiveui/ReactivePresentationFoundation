# XAML name attributes validation

This fixture covers `RuntimeNamePropertyAttribute`, `UidPropertyAttribute` and `DictionaryKeyPropertyAttribute`. See the [consumer guide](../../docs/xaml-name-attributes.md). Its evidence is limited to managed attributes, stored strings and ordinary CLR reflection.

## Contract and behavior evidence

`Metadata/Program.cs` reads metadata without executing the target. The selected canonical baseline is WindowsDesktop **10.0.13 System.Xaml reference metadata**. `records/reference-metadata.json` and `records/product-metadata.json` match exactly; `product-metadata.diff` is empty. The comparison includes declared public constructors, methods/accessors and properties, parameter names/flags, type flags and base type, raw custom attributes, and effective nullable states. All three types are public sealed attributes with a single `string name` constructor and read-only `string Name` getter. Effective nullable states for these string positions are `Unknown`. Raw `AttributeUsage` named-argument presence is part of the comparison, even where omitted arguments have the same CLR defaults.

The genuine managed **10.0.12 runtime** at `artifacts/reference-extension-oracle/System.Xaml.dll` is a separate behavior oracle. Its metadata is retained in `genuine-metadata.json`, and `genuine-metadata.diff` intentionally records differences from the chosen reference baseline: nullable attributes/states, compiler-generated getter attributes, and `TypeForwardedFromAttribute`. These differences must not be described as exact runtime-metadata parity. No Microsoft implementation bodies or private fields were used as implementation input.

`Probe/Program.cs` executes the genuine runtime and product separately. `genuine-oracle.json` and `product-probe.json` match after removing only the binary SHA-256 field (`product-probe.diff` is empty). Inputs include null, empty string, whitespace, ordinary and dotted names, embedded NUL and Unicode. The observations include exact input-reference preservation and repeated getter results.

`BinaryCaller` was compiled against the 10.0.13 reference assembly, then run with the genuine runtime and with the actual product using the unchanged caller binary. Both retained caller results pass; `actual-product.sha256` records identical caller hashes for both runs. This demonstrates the exercised constructor/getter calls, not general assembly compatibility.

`FocusedTests/Contracts.cs` contains two actual-product tests. `PreserveNames` checks exact string reference preservation, adding a 4096-character input. `InheritAndReplace` checks ordinary inherited attribute lookup and replacement on a derived class. The focused run passed **2/2 tests**. The gate's `coverage/receipt.json` selects the three whole product source files without line ranges: **6/6 executable lines (100%)**, **0/0 branches (N/A)**. This is scoped coverage, not the collector's whole-assembly percentage. The composed product's tests and gate were rerun successfully.

The shared strict net10.0 composed product build passed with **zero warnings and zero errors in 6.02 seconds**. Its local log is `artifacts/xaml-attributes-composed-v3/build.log` (ignored logs may require an explicit path when searching). `final-source-product.sha256` binds the selected sources to product DLL SHA-256 `b6509d046a6b5a8c97a07905d230691cc5f19aa8a69b320791c58744d854fb20` and PDB SHA-256 `bd68bafceadb0b31cac06f44760fd8de220df9307785f51792f6efdf2098a9a0`. `actual-product.sha256` also identifies the focused test's copied DLL/PDB.

## Fresh verification

Retained `records/` are frozen capture evidence. Do not direct a fresh run into them or overwrite their reports, hashes or diffs. From the repository root in the provisioned workspace, use a new output directory:

```sh
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
evidence_dir=$(mktemp -d "$PWD/artifacts/xaml-name-fresh-XXXXXX")
dotnet build src/RPF.System.Xaml/RPF.System.Xaml.csproj -c Release -f net10.0 -m:1 -p:UseSharedCompilation=false --nologo
dotnet run --project validation/XamlNameAttributes/FocusedTests -c Release -- \
  --coverage --coverage-output-format cobertura \
  --coverage-output coverage.cobertura.xml --results-directory "$evidence_dir"
dotnet run --project validation/ChangedCodeCoverage -c Release -- \
  --source-root "$PWD" --report "$evidence_dir/coverage.cobertura.xml" \
  --receipt "$evidence_dir/receipt.json" \
  --file src/RPF.System.Xaml/Markup/RuntimeNamePropertyAttribute.cs \
  --file src/RPF.System.Xaml/Markup/UidPropertyAttribute.cs \
  --file src/RPF.System.Xaml/Markup/DictionaryKeyPropertyAttribute.cs
sha256sum src/RPF.System.Xaml/bin/Release/net10.0/System.Xaml.dll \
  src/RPF.System.Xaml/bin/Release/net10.0/System.Xaml.pdb > "$evidence_dir/product.sha256"
```

These commands rebuild the product and collect fresh focused evidence; they do not recreate every retained metadata/oracle/caller capture or guarantee the historical binary hashes. There is no fixture `run.sh`. The focused project references the actual Release net10.0 product DLL, not linked product source. Keep the DLL, matching PDB, source hashes and collector output together.

For separate probe observations, build `validation/XamlNameAttributes/Probe` and execute its Release DLL with two arguments: the absolute target assembly path and a fresh output JSON path. Run genuine and product in separate processes with `COMPlus_ReadyToRun=0`; compare JSON after removing only `sha256`. The metadata program takes the WindowsDesktop reference directory, .NETCore.App reference directory, MetadataLoadContext DLL path, output JSON path, and optional target assembly path. Its project pins SDK 10.0.401's MetadataLoadContext path; inspect the project and tool inputs before moving environments.

Prerequisites include the setup activation script, restored dependencies, WindowsDesktop reference pack 10.0.13, .NETCore.App reference pack 10.0.12, SDK 10.0.401's MetadataLoadContext library and the separately staged genuine oracle. `inputs.sha256` identifies the reference/oracle and caller inputs. These captures support the selected attribute contract only; no parser or loader integration is claimed.
