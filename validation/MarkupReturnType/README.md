# Markup return-type compatibility fixtures

These C# projects verify the public return-type attribute without loading Microsoft implementation assemblies. `ReferenceFixture` compiles against Microsoft's public WPF reference pack. `SourceFixture` compiles the same C# source against RPF. Both enable nullable analysis and treat warnings as errors. The host executes either caller in a private assembly context against the selected RPF `System.Xaml.dll`.

```sh
dotnet build src/RPF.System.Xaml/RPF.System.Xaml.csproj -c Release -f net10.0
dotnet build validation/MarkupReturnType/ReferenceFixture/ReferenceFixture.csproj -c Release
dotnet build validation/MarkupReturnType/SourceFixture/SourceFixture.csproj -c Release
dotnet build validation/MarkupReturnType/Host/Host.csproj -c Release
dotnet validation/MarkupReturnType/Host/bin/Release/net10.0/Host.dll src/RPF.System.Xaml/bin/Release/net10.0 validation/MarkupReturnType/ReferenceFixture/bin/Release/net10.0-windows/ReferenceFixture.dll
dotnet validation/MarkupReturnType/Host/bin/Release/net10.0/Host.dll src/RPF.System.Xaml/bin/Release/net10.0 validation/MarkupReturnType/SourceFixture/bin/Release/net10.0/SourceFixture.dll
```

Both runtime checks return marker 31 and exit 0. For a frozen runtime, set `ProductDirectory` when building `SourceFixture` and pass the same absolute runtime directory to the host. The host records the caller's before/after hash and the actual private-context implementation path/hash. It requests only the .NET runtime, including on Linux.

Two intentionally failing compiler probes can be selected with `-p:ProbeFile=InvalidUsage` or `-p:ProbeFile=LegacyWarnings` on either fixture project. `InvalidUsage` must fail with CS0579 for duplicate application and CS0592 for a struct target. `LegacyWarnings` must produce two CS0618 diagnostics, promoted to errors by the fixture policy, for the obsolete constructor/property. The messages must match between WPF and RPF. Preserve the successful caller DLL before running these negative builds.

`MetadataReader` inspects only declaration metadata and public custom-attribute blobs. It never requests a target method body. Run it with public reference and candidate assembly paths to capture usage, obsolete, and nullable metadata:

```sh
dotnet run --project validation/MarkupReturnType/MetadataReader/MetadataReader.csproj -c Release -- /absolute/reference/System.Xaml.dll /absolute/rpf/System.Xaml.dll
```

The fixtures deliberately accept null/legacy state according to RPF's documented public-contract interpretation. Their Linux pass does not establish unspecified native WPF constructor behavior. No native Windows/macOS or full XAML-parser certification is implied.

`SourceFixture` uses a plain SDK and an explicit System.Xaml reference. The
separate `SourceSdk` project imports RPF's actual SDK props/targets and links the
same physical `Shared/Calls.cs`:

```sh
dotnet build validation/MarkupReturnType/SourceSdk/MarkupReturnType.SourceSdk.csproj -c Release -warnaserror -p:RpfRuntimeDirectory=/absolute/products -p:RPFCompilerPath=/absolute/RPF.Xaml.Compiler.dll
dotnet validation/MarkupReturnType/Host/bin/Release/net10.0/Host.dll /absolute/products validation/MarkupReturnType/SourceSdk/bin/Release/net10.0/MarkupReturnType.SourceSdk.dll
```

Resolved references are recorded under `obj/Release/net10.0`. Select actual-SDK
negative probes by setting `SharedCallerPath` to the absolute shared
`InvalidUsage.cs` or `LegacyWarnings.cs`. Preserve the successful DLL before those
intentionally failing builds. Compare all diagnostics with the genuine build,
including shared fixture analyzer diagnostics, rather than hiding additional
messages. The [current record](../../docs/validation/markup-extension-return-type-current/README.md)
labels the execution epoch and both source-fixture kinds separately.
