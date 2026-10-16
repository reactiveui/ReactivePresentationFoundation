# XAML schema context settings validation

This fixture validates the public contract and stored-value/copy behavior of `System.Xaml.XamlSchemaContextSettings`. See the [consumer guide](../../docs/xaml-schema-context-settings.md). Schema-engine integration is outside this evidence.

## Evidence and scope

`Metadata/Program.cs` inspects the WindowsDesktop **10.0.13 reference assembly** through MetadataLoadContext without executing it. It records the selected type's complete declared public/protected metadata: type flags, inheritance, interfaces, constructors, methods/accessors, properties, fields/events, parameters, attributes, modifiers and nullable metadata. Normalized reference and actual-product metadata match exactly. No Microsoft method bodies or private fields were inspected; this is a selected-type comparison, not whole-assembly parity.

`Probe/Program.cs` separately executes the official managed System.Xaml **10.0.12 runtime oracle** and the product, with `COMPlus_ReadyToRun=0`. This runtime version is distinct from the 10.0.13 metadata baseline. Normalized observations match exactly after removing only the binary SHA-256 field. The eleven rows cover default construction, null copy, all four Boolean combinations for base and derived sources, and derived null copying. Each copy case observes both stored values, derived-constructor delegation, isolation after source mutation, source state after copy mutation, distinct identity and the exact base copy type. The derived source hides both properties with getters returning true; copying still uses the base properties.

`FocusedTests/Contracts.cs` contains three actual-product tests for defaults/null copy, exhaustive copy/mutation behavior, and metadata. All three passed against the Release System.Xaml DLL. The whole-file coverage gate for `src/RPF.System.Xaml/XamlSchemaContextSettings.cs` passed at **12/12 executable lines and 2/2 branches (100%)**, with no source ranges excluded. The actual-product tests and gate were rerun against the composed product, and source hashes were verified. The shared strict net10.0 product build passed with **zero warnings and zero errors**; its local artifacts are under `artifacts/xaml-settings-v2-composed/`.

## Reproduce

Run from the repository root in the provisioned workspace, after building the product and the coverage gate tool:

```sh
source /workspace/setup/activate.sh
dotnet build src/RPF.System.Xaml/RPF.System.Xaml.csproj -c Release -f net10.0 -m:1 -p:UseSharedCompilation=false --nologo
dotnet build validation/ChangedCodeCoverage -c Release -m:1 -p:UseSharedCompilation=false --nologo
bash validation/XamlSchemaContextSettings/run.sh /absolute/path/to/new-evidence
```

The runner accepts one optional argument: the evidence directory. Without it, it creates `artifacts/xaml-schema-context-settings/run-XXXXXX`. Use a fresh directory. It always reads the product at `src/RPF.System.Xaml/bin/Release/net10.0/System.Xaml.dll`, with its accompanying PDB; it does not build that product automatically and does not accept a product-path argument.

The runner rebuilds Metadata, Probe, FocusedTests and Strict with `SchemaUseProduct=true` and project-reference builds disabled. Strict compiles the selected source with repository build properties; the focused tests reference the actual product DLL. It compares normalized metadata and probe results, runs the tests with Cobertura coverage, and invokes the already-built ChangedCodeCoverage tool with `--no-build` for the whole source file. It then captures product DLL/PDB/source hashes, the current HEAD and a source snapshot diff. This fresh run does not itself reproduce the separate composed shared-build capture.

Prerequisites include `/workspace/setup/activate.sh`, `jq`, WindowsDesktop reference pack 10.0.13, .NETCore.App reference pack 10.0.12, SDK 10.0.401's MetadataLoadContext library, restored dependencies and the staged oracle at `artifacts/reference-extension-oracle/System.Xaml.dll`. The runner does not download the oracle. Inspect its explicit workspace paths before using another environment.

## Retained records

`records/result.json` summarizes the actual-product capture at `artifacts/xaml-schema-context-settings/actual-product-final/`, including the separate composed-build location. `reference-metadata.json` and `product-metadata.json` retain the metadata comparison inputs; `oracle.json` and `product-probe.json` retain observations and binary hashes. The two comparison diffs are empty. `input-sha256.txt` identifies the source, reference assembly and runtime oracle; `product-sha256.txt` identifies the captured product DLL, PDB and source.

`isolated-coverage.json` and `isolated-coverage.cobertura.xml` retain an earlier isolated-library coverage receipt and report. The separate `coverage-receipt.json` records the later actual-product run, binding its source and report hashes. The actual-product raw report and local build/test logs remain under the artifact directory and are not all committed. Both scopes report 12/12 line and 2/2 branch totals. Fresh runs produce their own receipts and hashes.

`baseline.txt` records HEAD at capture time, not a guaranteed common producer-build parent for every retained artifact. `product.diff` records the selected source as an addition. Interpret these records together with their explicit hashes and capture paths; they establish bounded settings-container evidence, not schema-engine or general XAML support.
