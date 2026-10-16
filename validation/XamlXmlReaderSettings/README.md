# XAML XML reader settings validation

This fixture validates the public shape and stored-value/copy behavior of `System.Xaml.XamlXmlReaderSettings`. The [consumer guide](../../docs/xaml-xml-reader-settings.md) describes its four declared and six inherited properties. Runtime reader integration is outside this evidence.

## Contract and behavior

The public metadata baseline is WindowsDesktop reference **10.0.13**. The separate managed behavioral oracle is Microsoft System.Xaml runtime **10.0.12**, executed on Linux with ReadyToRun disabled. The reference assembly is inspected through MetadataLoadContext and is never executed. `Metadata/Program.cs` records public/protected type flags, inheritance, constructors, methods/accessors, properties, fields/events, parameters, attributes, modifiers and nullable metadata. Normalized product and reference shapes match exactly for the selected type; this is not a whole-assembly parity claim.

`Probe/Program.cs` invokes public constructors and properties in separate oracle/product processes. It observes default construction, null copying and **10,752 copy cases**: 128 combinations of seven booleans × four URI values × three assembly values × seven language values. URI cases include null, relative, absolute and empty relative; assembly cases include null, core and System.Xaml; language cases include null, empty, ordinary tags, an invalid-looking string and whitespace. Each case verifies equal values, URI/assembly/language identity, copying the inherited values into `XamlReaderSettings`, and isolation after source mutation. Excluding only the input binary SHA-256 field, normalized observations are byte-equal (10,754 rows including defaults/null copy).

`FocusedTests/Contracts.cs` contains three tests: defaults/null copy, exhaustive copy/mutation behavior, and public metadata. They reference the actual Release System.Xaml product DLL. The copy test uses a derived source, verifies both directions of assignment isolation and checks base-only copying. All three passed. The whole-new-file gate passed at **18/18 executable lines and 2/2 branches (100%)** in `src/RPF.System.Xaml/XamlXmlReaderSettings.cs`, with no excluded source ranges. This denominator is the selected file, not the entire assembly.

The composed strict net10.0 shared product build passed with zero warnings and errors; local build provenance is under `artifacts/xaml-settings-v2-composed/`. Source hashes were verified, and the actual-product tests and coverage gates were rerun for the composed product. These build artifacts are separate from the retained fixture records and from a fresh reproduction.

## Reproduce

Run from the repository root in the provisioned workspace. To validate the actual product, build it and pass its DLL as the runner's **second argument**:

```sh
source /workspace/setup/activate.sh
dotnet build src/RPF.System.Xaml/RPF.System.Xaml.csproj -c Release -f net10.0 -m:1 -p:UseSharedCompilation=false --nologo
bash validation/XamlXmlReaderSettings/run.sh /absolute/path/to/new-evidence /workspace/ReactivePresentationFoundation/src/RPF.System.Xaml/bin/Release/net10.0/System.Xaml.dll
```

Use a fresh evidence directory: the metadata writer creates new files exclusively. With a second argument, `run.sh` skips its product build and validates that supplied DLL, including its accompanying PDB for coverage/provenance. Without a second argument, it builds the small `Product` fixture, which links the two settings source files; that mode does not establish validation of the full product assembly. With no first argument, output goes to a new `/tmp/xaml-xml-reader-settings-XXXXXX` directory.

The runner requires `/workspace/setup/activate.sh`, the WindowsDesktop 10.0.13 reference directory, the .NETCore.App 10.0.12 reference pack, SDK 10.0.401's MetadataLoadContext library, `jq`, and the already staged `artifacts/reference-extension-oracle/System.Xaml.dll` runtime oracle. It does not download or stage the Microsoft binary. Inspect `run.sh` for exact toolchain paths before reproducing elsewhere.

The runner builds Metadata, Probe, FocusedTests and ChangedCodeCoverage; compares normalized metadata and observations; checks every copy result; runs the three tests with Cobertura coverage; and applies the whole-file gate. It writes build/test logs, raw metadata/probes, normalized comparison files, summaries, a coverage report and receipt, and `inputs.sha256` identifying the DLL, PDB, both settings sources and Microsoft inputs. Raw coverage and other generated artifacts are not all committed.

## Retained records

`records/reference-metadata-10.0.13.json` and `records/product-metadata.json` retain metadata inputs. `records/oracle-runtime-10.0.12.json` and `records/product-observations.json` retain normalized observations without binary hashes. `records/inputs.sha256` identifies the captured inputs. `records/coverage-receipt.json` records the source-bound whole-file gate; its absolute report path refers to the original local capture, not a checked-in coverage report. Fresh runs produce their own hashes and artifacts; the retained records and composed-build directory identify distinct captures.
