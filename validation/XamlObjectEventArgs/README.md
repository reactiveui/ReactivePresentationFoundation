# XAML object event arguments validation

This fixture checks the public shape and public-constructor behavior of `System.Xaml.XamlObjectEventArgs`. See the [consumer guide](../../docs/xaml-object-event-args.md). Its scope does not include reader/writer lifecycle integration, object-writer event delivery, writer line-information propagation, or BAML source URI propagation.

The metadata baseline is WindowsDesktop reference **10.0.13**. The behavioral oracle is the separately available official Microsoft System.Xaml managed runtime **10.0.12**, executed on Linux with ReadyToRun disabled. Reference assemblies supply public metadata and are not executed; Microsoft method bodies were not inspected. `Metadata/Program.cs` compares the selected declarations, flags, parameter names, attributes and effective nullability. The nine public API rows match: one constructor, four properties and four getters. The type is public, nonsealed and nonabstract, derives from `EventArgs`, and declares no public fields, events or setters. Reference-valued declarations have canonical oblivious nullable metadata.

`Probe/Program.cs` is compiled against the genuine 10.0.13 reference. The same unchanged caller binary executes against the genuine runtime and the product in separate processes. Its 18 cases cover null, an object, empty/nonempty strings, four boxed integer boundaries, relative/absolute URIs, a mutable list, `EventArgs.Empty`, and six `IXamlLineInfo` objects with available/unavailable information and zero, negative, positive and extreme coordinates. Null throws `ArgumentNullException` with parameter name `instance`. Every other case retains the exact reference on repeated reads, reports line/position zero and URI null, and leaves line-information getters untouched. The mutable-list case also checks visible mutations. Observations match exactly after excluding only the runtime binary hash.

`FocusedTests/Contracts.cs` contains seven tests: selected-assembly identity, null rejection, defaults/reference retention, mutable objects/independent events, line-information inputs, inheritance/shadow properties, and exact public surface/effective nullability. Both the agent's actual-product run and the independent root run passed all seven. Both whole-file gates covered 8/8 executable lines (100%) in `src/RPF.System.Xaml/XamlObjectEventArgs.cs`, with no excluded ranges and 0/0 reported branches (not applicable). The earlier isolated source-module receipt is retained separately; it is not the evidence for executing the actual product DLL.

The shared strict Release net10.0 build completed in 6.62 seconds with zero warnings and zero errors. The selected composed System.Xaml actor has SHA-256 `dc8708f2c1ea4ef6658edc2bbb450acb9f270a98b5b4718fa1aeafa9c3cb8aa7`. The runtime guard checks the selected actor's MVID against the assembly loaded from the focused-test output directory. DLL/PDB comparisons verify that coverage instrumentation restores the original runtime files.

## Reproduce

Run from the repository root in the provisioned workspace. Build and freeze the intended Release net10.0 product and its required parents first. The runner uses that existing product; it does not build product projects.

```sh
XAML_EVENT_ARGS_ASSEMBLY=/absolute/path/to/System.Xaml.dll \
  bash validation/XamlObjectEventArgs/run.sh /absolute/path/to/new-evidence
```

Without the environment override, the runner selects `src/RPF.System.Xaml/bin/Release/net10.0/System.Xaml.dll`. Its optional first argument selects the evidence directory; omission creates a temporary directory under `artifacts/xaml-object-event-args/`. Supply a matching PDB beside the DLL.

The runner expects the provisioned .NET 10 SDK/runtime, WindowsDesktop 10.0.13 references, .NETCore 10.0.12 references, SDK 10.0.401's `System.Reflection.MetadataLoadContext.dll`, `jq`, and the genuine runtime already staged at `artifacts/reference-extension-oracle/System.Xaml.dll`. It builds the Metadata, Probe and FocusedTests tools with project-reference builds disabled. The ChangedCodeCoverage tool must already be built because its invocation uses `--no-build`. Inspect `run.sh` for the exact local paths before running elsewhere.

The runner records product DLL/PDB/source hashes, compares metadata and observations, verifies caller immutability, asserts all 18 behavioral cases, checks runtime identity, runs the seven tests with coverage, verifies DLL/PDB restoration and applies the whole-file coverage gate.

## Retained records

`records/reference-metadata.json` and `records/product-metadata.json` retain canonical and actual-product metadata. `records/oracle-runtime-10.0.12.json` and `records/product-observations.json` retain the matching public observations. `records/caller-input.sha256` pins the unchanged genuine-reference caller; `records/product-inputs.sha256` pins the composed DLL, PDB and source. `records/validation-inputs.sha256` identifies fixture inputs, and `records/comparison.json` summarizes the bounded comparison.

`records/coverage-receipt.json` retains the agent's actual-product gate, and `records/runtime-guard.json` retains its actor/runtime identity check. `records/root/` retains the independent seven-test run log, compressed coverage report, coverage receipt and execution-input before/after checks. These receipts bind the coverage reports to the source hash; their absolute report paths identify original local captures. The compressed root coverage report is retained alongside its receipt.

`records/product-build/` retains the shared strict build log and source-input before/after checks. `records/isolated-metadata.json`, `records/isolated-observations.json` and `records/isolated-coverage-receipt.json` retain earlier source-module evidence separately. A fresh reproduction creates its own artifacts and provenance.
