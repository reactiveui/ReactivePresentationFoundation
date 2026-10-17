# XamlObjectReader parity and reproduction

This package records public API metadata and managed observations for the RPF `XamlObjectReader`. The current implementation is in `src/RPF.System.Xaml/XamlObjectReader.cs`, `XamlObjectNode.cs`, and `XamlObjectGraph.cs`. The reader eagerly describes an existing graph and then exposes its ordered nodes through `Read()`; see the [user guide](../../docs/xaml-object-reader.md) for its behavior and limits.

## Verified product result

The final same-caller run is recorded under `records/actual-v131/`. It passed 178 public cases against the actual Release product DLL, with zero stable observation differences. The set consists of the original 142 immutable cases plus 36 cases from the V119 replacement. Older 27-case and 18-case supplements were not added again. The comparison excludes only `raw` on exact six-key typed-error records; all other fields, including recursive inner exceptions, are compared. Raw diagnostics and their differences remain in the records. It does not compare `StackTrace` or `TargetSite` for equality.

The run's exit code is zero. Before launch, the actor and caller bytes and assembly identities were checked; during collection, immutable source hashes and loaded runtime paths/MVIDs were captured; after restoration, recursive inventories and manifests were checked unchanged. The detailed records are `actual-observations.json`, its audit file, `actual-manifest.json`, `actual-restoration.json`, and the pre/post launch checks in that directory.

Coverage was collected from a single unfiltered run against the actual product DLL. The three new implementation files each meet the 98% line and branch gates, and complete coverage of the selected implementation plus the one changed internal factory line also passes:

| Scope | Lines | Branches |
| --- | ---: | ---: |
| `XamlObjectReader.cs` | 26/26 | 10/10 |
| `XamlObjectNode.cs` | 4/4 | 0/0 |
| `XamlObjectGraph.cs` | 471/471 | 419/424 |
| Complete selected source, including `ValueSerializer.Adapters.cs` line 16 | 502/502 | 431/436 |

The complete coverage receipt reports 100% line coverage and 98.853% branch coverage, above the 98% gate. The changed line in `Markup/ValueSerializer.Adapters.cs` is the internal value-serializer factory and has 2/2 branches covered. Per-file gates and the complete selection are retained in `records/actual-v131/coverage-gates/`.

## Public oracle and metadata

The genuine-runtime oracle is separate from product validation. Its caller is frozen in the records and executes against the official System.Xaml 10.0.12 runtime. Public metadata is captured separately from the WindowsDesktop 10.0.13 reference pack using `MetadataLoadContext`; that version is not the runtime oracle. The canonical metadata comparison records 21 public/protected declarations with strong matches in `records/metadata-root-v130/`.

The oracle uses only public calls and caller-owned fixtures. It compares node getters and read sequences, object identity, lifecycle behavior, and observable callback traces. Coverage includes namespace and member descriptors, logical namespace/member overrides, constructor arguments, services and converters, visibility, collection interfaces and getter failures, and collections whose enumerators must not be disposed by the reader. It does not inspect private Microsoft state or implementation bodies. Product `ValueSerializer` discovery policy remains as it was; the narrow internal factory addition does not broaden that policy.

The public implementation reference is Microsoft's WPF [`XamlObjectReader.cs`](https://raw.githubusercontent.com/dotnet/wpf/main/src/Microsoft.DotNet.Wpf/src/System.Xaml/System/Xaml/XamlObjectReader.cs), SHA-256 `0968130d9ded247b3caddbccf63e4f27dc8ec8a67ee11deb3bef4c36a73ec228`. The corresponding [MIT license](https://raw.githubusercontent.com/dotnet/wpf/main/LICENSE.TXT) has SHA-256 `ae48df11a335dc1a615f4f938b69cba73bcf4485c4f97af49b38efb0f216353b`. The implementation is source-guided and validated against genuine public behavior; this evidence does not claim full WPF or native-platform parity.

## Reproducing the genuine-runtime observations

For the strong 21-row product declaration gate, use the `object` profile in [XamlConcreteReaderMetadata](../XamlConcreteReaderMetadata/README.md). The older metadata helper below retains its original exploratory role.

Use a new output directory so the recorded observations remain immutable. The metadata tool builds against the selected SDK and uses the WindowsDesktop 10.0.13 reference pack only to inspect public declarations. Build `Metadata/Metadata.csproj` and `Oracle/Oracle.csproj` in Release with the repository's ordinary ReadyToRun setting. Run the metadata executable without arguments to emit the canonical metadata; it also accepts assembly paths for SHA-256/MVID identities and `--summary <case-directory>` to summarize observations.

`run-oracle.sh` stages the genuine runtime assemblies and frozen caller, then runs the requested public cases with `COMPlus_ReadyToRun=0` and `DOTNET_PROCESSOR_COUNT=2`. It retains process exits, stderr, node getter results (including inactive fields), identities, repeated reads, lifecycle calls, callback traces, and managed exception text/inner chains. The script runs the genuine oracle only; it does not build or test the product implementation. For a new actual-product validation, use the repository's focused validation workflow and write its outputs to a separate attempt directory; do not overwrite `records/actual-v131/`.
