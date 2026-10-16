# DispatcherObject unchanged-source fixture

`Shared/Caller.cs` is included unchanged by both projects. `Genuine` uses Microsoft's public Windows Desktop reference pack; `SourceSdk` imports this repository's actual RPF SDK with an explicit coherent product closure. Both keep nullable warnings as errors. `Run` checks ordinary derivation, forwarding and Application/FrameworkElement inheritance; `CanonicalMetadata` independently checks the selected nullable and EditorBrowsable contracts.

From the repository root, with .NET SDK 11 available (the fixture itself targets .NET 10):

```sh
dotnet build validation/DispatcherObjectContracts/Genuine/Genuine.csproj -c Release -warnaserror
dotnet build validation/DispatcherObjectContracts/SourceSdk/SourceSdk.csproj -c Release -warnaserror -p:RpfRuntimeDirectory=/absolute/coherent-products -p:RPFCompilerPath=/absolute/RPF.Xaml.Compiler.dll
dotnet build validation/DispatcherObjectContracts/Metadata/Metadata.csproj -c Release -warnaserror
dotnet validation/DispatcherObjectContracts/Metadata/bin/Release/net11.0/Metadata.dll /absolute/coherent-products /absolute/windowsdesktop10.0.13/ref/net10.0 /absolute/netcore10.0.13/ref/net10.0
```

The metadata tool reads public/protected definitions only and does not execute Microsoft references or inspect their bodies. Its optional reference directories default to the pinned execution-environment paths. It records descendant declarations separately rather than claiming their completion. The C# ShapeProof tool accepts `metadata <two-row-jsonl>` to compare the selected base surface; its other mode accepts `<own-before-products> <own-after-products> <before-template> <after-template> [netcore-ref-directory]` and compares only own DispatcherObject fields/layout and source execution tokens. It uses Roslyn and MetadataLoadContext supplied by the active SDK.

To execute a genuine fixture, stage the retained `DecoratorRecovery.PortableHost` and `RPF.Wpf.Compatibility` loader with the intended RPF closure, then pass the genuine DLL, `DispatcherObjectContracts.Caller`, entry `Run` or `CanonicalMetadata`, and a new observation directory. A successful check returns marker31. Reference assemblies are never used as runtime implementations.
