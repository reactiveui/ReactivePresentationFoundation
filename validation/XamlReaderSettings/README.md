# XAML reader settings validation

This fixture validates the public shape and stored-value/copy behavior of `System.Xaml.XamlReaderSettings`. See the [consumer guide](../../docs/xaml-reader-settings.md) for defaults and usage. It does not exercise a runtime XAML reader or establish enforcement of the settings.

The public-shape baseline is WindowsDesktop reference metadata **10.0.13**. The behavioral oracle is the separate Microsoft System.Xaml runtime **10.0.12**, executed on Linux with ReadyToRun disabled. These are distinct inputs; the reference assembly is inspected as metadata and is not executed. `Metadata/Program.cs` compares public/protected type, constructor, property, accessor, parameter, attribute and nullable metadata. The normalized product and reference shapes match exactly.

`Probe/Program.cs` invokes public constructors and properties in separate product/oracle processes. Its 194 rows are default construction, null copying and 192 copy permutations: 16 combinations of four booleans × four URI values × three assembly values. URI cases are null, relative, absolute and empty relative; assembly cases are null, the core assembly and System.Xaml. Each copy retains equal values and URI/assembly identity after source mutation. After excluding each assembly's binary SHA-256 field, the normalized observation files are byte-equal.

`FocusedTests/Contracts.cs` contains three tests: defaults/null copy, all copy/mutation permutations, and public metadata. They reference the actual Release System.Xaml DLL rather than a linked source substitute. All three passed under the strict fixture build. The whole-file coverage gate passed at 100%: 24/24 reported executable lines and 2/2 branches in `src/RPF.System.Xaml/XamlReaderSettings.cs`, with no source-line ranges excluded. This denominator is the settings file, not the whole System.Xaml assembly. Strict Release product builds also passed for net8.0, net9.0, net10.0 and net11.0 with zero warnings and errors; that build matrix is separate from the runner below.

## Reproduce

Run from the repository root in the provisioned workspace. First build the product and its required parents; the runner deliberately uses `BuildProjectReferences=false` for its tools and does not build the product:

```sh
source /workspace/setup/activate.sh
dotnet build src/RPF.System.Xaml/RPF.System.Xaml.csproj -c Release -f net10.0 -m:1 -p:UseSharedCompilation=false --nologo
bash validation/XamlReaderSettings/run.sh /absolute/path/to/new-evidence
```

The runner expects the Release net10.0 DLL/PDB, `/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0`, the 10.0.12 core reference pack, SDK 10.0.401's MetadataLoadContext library, `jq`, and an already staged `artifacts/reference-extension-oracle/System.Xaml.dll` containing the 10.0.12 runtime oracle. It does not download or stage that Microsoft binary. Inspect `run.sh` for the exact provisioned paths before reproducing elsewhere. Omitting the output argument creates a temporary directory beneath `artifacts/xaml-reader-settings/`; that parent directory must already exist.

`run.sh` builds Metadata, Probe, FocusedTests and ChangedCodeCoverage, compares normalized metadata and behavior, checks all 192 copy results, runs the three tests with coverage, and applies the whole-file coverage gate. It writes build/test logs, raw metadata and probes, normalized comparisons, coverage reports/receipt, product DLL/PDB/source hashes, a source snapshot diff and `baseline.txt` to the evidence directory. `baseline.txt` captures the checkout HEAD at execution time; it is not a universal identifier for every product build or retained capture. Build the intended product source first and use the hashes to identify the actual inputs.

## Retained records

`records/reference-metadata-10.0.13.json` and `records/product-metadata.json` retain the shape inputs. `records/oracle-runtime-10.0.12.json` and `records/product-observations.json` retain the normalized, byte-equal observations without binary hashes. `records/inputs.sha256` identifies the captured product DLL, PDB and settings source. `records/coverage-receipt.json` retains the source-bound whole-file gate result; its absolute report path names the original local capture and is not a checked-in coverage report. These records preserve the bounded evidence; a fresh runner invocation produces its own artifacts and provenance.
