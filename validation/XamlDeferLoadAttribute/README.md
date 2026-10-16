# XamlDeferLoadAttribute validation

This fixture validates the managed constructor, property and `AttributeUsage` contract of `System.Windows.Markup.XamlDeferLoadAttribute`. See the [consumer guide](../../docs/xaml-defer-load-attribute.md). Loader activation, native WPF, XAML loading, parser integration and rendering are outside the evidence, as recorded in [scope.txt](records/product/scope.txt).

## Comparisons and tests

`Metadata/Program.cs` uses MetadataLoadContext to inspect the selected type in the WindowsDesktop **10.0.13 reference assembly**, without executing the reference assembly or inspecting Microsoft method bodies/private fields. Its declared public/protected metadata includes type identity and flags, base type, attributes, constructors, methods/accessors, properties, fields/events, parameters, custom modifiers and nullable metadata. The actual-product normalized shape matches exactly, including the two constructors, four getter-only properties, canonical `AttributeUsage`, and legacy unknown nullable states. This is selected-type evidence, not assembly-wide parity.

`Probe/Program.cs` is compiled against that genuine reference assembly and calls the API directly. The same compiled caller executes separately against the official Microsoft **10.0.12 win-x64 managed runtime System.Xaml.dll** and the actual Release product DLL, with `COMPlus_ReadyToRun=0` on Linux. The caller hash is checked after both executions. This is a separate runtime baseline from the 10.0.13 metadata reference. All **114 rows** match: 49 string-argument combinations, 64 Type-argument combinations and one tracking-Type observation. Comparison selects `.rows`, excluding only the enclosing binary hash. Rows cover null argument order, opaque and unusual names, several type forms, stored values, repeated getters and eager name snapshots in loader/content order.

`FocusedTests/Contracts.cs` contains three tests: opaque names and identity; type identity and ordered name snapshots (including null names from custom Types); and null validation/order before name access. All three passed against the actual product. The whole-file coverage receipt reports **18/18 executable lines (100%)** and **0/0 instrumented branches (N/A)**, passing the 98% gate without source-range exclusions. Zero reported branches does not measure framework-internal null-check branches. The actual-product tests and coverage gate were also rerun against the composed product with source identity checked; fresh runs have their own artifact identities.

## Reproduce without replacing frozen evidence

From the repository root in the provisioned workspace:

```sh
source /workspace/setup/activate.sh
dotnet build src/RPF.System.Xaml/RPF.System.Xaml.csproj -c Release -f net10.0 -m:1 -p:BuildProjectReferences=false -p:UseSharedCompilation=false --nologo
bash validation/XamlDeferLoadAttribute/run.sh /absolute/path/to/new-evidence
```

Always supply a fresh evidence directory: the runner's default is the committed `records/product` directory. It reads the actual product at `src/RPF.System.Xaml/bin/Release/net10.0/System.Xaml.dll` with its PDB; it does not build the product. It builds Metadata, Probe, FocusedTests and the coverage gate, checks pinned reference/oracle inputs, compares metadata and runtime rows, verifies the unchanged caller, runs focused tests/coverage, and captures hashes and environment information. It does not regenerate the earlier isolated-source capture.

Prerequisites include `/workspace/setup/activate.sh`, `jq`, the .NET SDK 10.0.401 MetadataLoadContext library, WindowsDesktop reference pack 10.0.13, .NETCore.App reference pack 10.0.12, restored dependencies, and the staged official runtime DLL, WindowsBase DLL and package under `artifacts/reference-extension-oracle/`. The runner does not download the oracle. Its workspace-specific paths and pins are explicit in `run.sh`.

## Frozen records and provenance

The implementation and evidence were committed in `9fb18ba1`. [records/product](records/product) retains the actual-product metadata, oracle/product observations, normalized shapes/rows and empty comparison diffs. `compiled-caller-before.sha256` identifies the genuine reference-compiled caller. `provenance.sha256` binds the captured DLL/PDB, selected source and build/fixture inputs; `product-sources.sha256` and `generation-dependencies.sha256` retain broader source and generation inputs. `runner.sha256` identifies the capture script. The coverage receipt binds its source hash and raw report hash; the retained TUnit JSON and HTML report record the focused run. Not all raw reports and local logs are committed.

`baseline.txt` records capture-time HEAD `9ab2c002b7bd1cb0519977cf477bf94337d20bfc`, before the feature commit. Read it with the explicit hashes rather than treating it as the feature commit or proof that every binary came from that Git tree. The committed product DLL SHA-256 is `758743fd416657e20ff85b4d92bf166b20d2aadc9c7978ff3c0c7a9b00d13753`; the selected source SHA-256 is `85d2c146c3f200e560ec84176dff0fce539db02c06282772b571fad89e610116`. These identify the historical capture; later composed builds can change the assembly hash while retaining the selected source contract.

The parent `records` directory separately retains the earlier isolated-source metadata, observations, comparison diffs, provenance and coverage. `SourceModule` compiles the selected source alone for that scope. Keep those records distinct from `records/product`; they do not substitute for actual-product validation. Reproduction produces new evidence and must preserve both frozen snapshots.
