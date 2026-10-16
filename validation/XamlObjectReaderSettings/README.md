# XAML object reader settings validation

This fixture checks the public shape and stored-value behavior of `System.Xaml.XamlObjectReaderSettings`, including its six inherited settings and copying those values through `XamlReaderSettings`. See the [consumer guide](../../docs/xaml-object-reader-settings.md). It does not exercise an object-reader pipeline or establish visibility enforcement.

The metadata baseline is WindowsDesktop reference **10.0.13**. The behavioral oracle is the separately available official Microsoft System.Xaml managed runtime **10.0.12**, executed on Linux with ReadyToRun disabled. These versions are distinct inputs. Reference assemblies are inspected as metadata, not executed. `Metadata/Program.cs` captures the selected public/protected surface, including constructor, property, accessor, parameter, attribute and nullable metadata. Normalized reference and actual-product shapes match: one public parameterless constructor, one declared Boolean property, and no copy constructor.

`Probe/Program.cs` runs public operations in separate oracle/product processes. Its 389 rows comprise defaults, null base copying, declared-constructor inspection, a derived-instance base copy, an independent default instance, and 384 base-copy cases: 32 combinations of five Boolean properties × four URI values × three assembly values. URI inputs are null, relative, absolute and empty relative; assemblies are null, the core assembly and System.Xaml. All 384 copies retain the six inherited values and URI/assembly identity after source mutation. The object-specific flag is not part of the base copy. Normalized observations, excluding the binary SHA-256 field, are byte-equal.

`FocusedTests/Contracts.cs` has four tests covering defaults/mutations, inherited-state permutations/base copying, derived shadow properties/base copying, and exact public surface. The earlier isolated source-module run passed all four with 4/4 executable lines covered. The subsequent root run of `run.sh` at `artifacts/xaml-object-reader-settings-v2-root-product` validated the actual Release product DLL: metadata and behavioral comparisons passed, all four tests passed, and the whole-file gate covered 4/4 executable lines (100%) and 0/0 branches (not applicable). Coverage is scoped to `src/RPF.System.Xaml/XamlObjectReaderSettings.cs`, with no line ranges excluded; it does not measure the entire assembly. The strict shared net10.0 product build containing the object, XML and schema settings also passed with zero warnings/errors; its evidence is under `artifacts/xaml-settings-v2-composed`.

## Reproduce

Run from the repository root in the provisioned workspace. Build the product and required parents first; the runner uses the existing Release net10.0 product and disables project-reference builds for its tools:

```sh
source /workspace/setup/activate.sh
dotnet build src/RPF.System.Xaml/RPF.System.Xaml.csproj -c Release -f net10.0 -m:1 -p:UseSharedCompilation=false --nologo
bash validation/XamlObjectReaderSettings/run.sh /absolute/path/to/new-evidence
```

The recorded composed build, after its parents were available, used `-f net10.0 -p:TargetFramework=net10.0 -p:BuildProjectReferences=false -m:1 -p:UseSharedCompilation=false --disable-build-servers` with `DOTNET_PROCESSOR_COUNT=2`.

`run.sh` expects `/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0`, `/workspace/toolchains/dotnet/packs/Microsoft.NETCore.App.Ref/10.0.12/ref/net10.0`, SDK 10.0.401's `System.Reflection.MetadataLoadContext.dll`, `jq`, and the staged 10.0.12 runtime oracle at `artifacts/reference-extension-oracle/System.Xaml.dll`. It does not stage or download the oracle. Inspect the script's exact paths before reproducing elsewhere. Its optional first argument is an evidence directory; omission creates a temporary directory beneath `artifacts/xaml-object-reader-settings/` after creating that parent.

The runner builds the Metadata, Probe, FocusedTests and ChangedCodeCoverage projects, compares normalized metadata and behavior, explicitly checks the 384 base-copy results, runs tests with coverage, and applies the whole-file gate. It saves logs, raw/normalized captures and diffs, coverage reports/receipt, DLL/PDB/source hashes, a source snapshot diff and the execution-time checkout HEAD in `baseline.txt`. Build the intended product first and use hashes to identify inputs; HEAD alone does not identify a dirty product build.

## Retained records

`records/reference-metadata.json` and `records/product-metadata.json` preserve reference and actual-product metadata. `records/oracle-runtime-10.0.12.json` and `records/product-observations.json` preserve the normalized, byte-equal behavior. `records/product-inputs.sha256` identifies the actual product DLL, PDB and settings source; `records/coverage-receipt.json` binds the actual-product whole-file gate to source and report hashes. Its absolute report path identifies the original local capture, not a checked-in coverage report.

`records/isolated-product-metadata.json`, `records/isolated-inputs.sha256` and `records/isolated-coverage-receipt.json` retain the earlier source-module evidence separately. `records/validation-inputs.sha256` identifies fixture inputs. These bounded retained records complement the actual-product run; a fresh invocation produces its own artifacts and provenance.
