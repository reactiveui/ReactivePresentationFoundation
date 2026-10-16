# OnPropertyChanged named-argument compatibility

`Genuine` and `SourceSdk` compile the same physical `Shared/Caller.cs` with nullable analysis and warnings as errors. The caller derives from `DependencyObject` and invokes `OnPropertyChanged(e: change)`. The genuine project uses the installed WPF reference pack; the SDK project uses RPF's real SDK imports and a guarded candidate product directory.

From the repository root, with the required .NET SDK/reference packs installed:

```sh
dotnet build validation/DependencyObjectNotificationParameter/Genuine/Genuine.csproj -c Release
dotnet build validation/DependencyObjectNotificationParameter/SourceSdk/SourceSdk.csproj -c Release -p:CandidateRuntimeDirectory=/absolute/path/to/products
```

Build the current `src/RPF.Xaml.Compiler` first. The SDK fixture defaults `RPFCompilerPath` to its full DLL path in this checkout; an explicit full DLL path may also be supplied. Genuine compilation passes. The unchanged source fails against the earlier RPF declaration with CS1739 and passes after the parameter repair. No warning suppression or caller adjustment is involved.

The shared source SHA-256 is `5be230685b0d26d86d282a3921a3a22fec686ba5bc7cbfaec91437358371d547`. It is a byte-identical relocated copy of the original frozen caller. Project location affects compiled library hashes: the original genuine library, relocated genuine library and SDK libraries are recorded separately rather than presented as one binary.

`EvidenceTools` are audit utilities, not a portable product dependency. Their project hints and metadata resolvers require the pinned SDK/reference layout under `/workspace/toolchains`, including .NET/WPF 10.0.13 references and the recorded Roslyn/MetadataLoadContext SDK paths. `RuntimeProof` targets .NET 10; the other tools target their recorded SDK framework. Adapt those audit paths before using a different toolchain installation.

Tool arguments are:

| Tool | Arguments |
| --- | --- |
| SourceProof | before-source-root, current-source-root, candidate-products, 52-path list |
| ILProof | own-before DLL, own-after DLL, report JSON |
| ContractProof | before-products, after-products, complete managed dependency fallback |
| RuntimeProof | products, compiled fixture DLL, expected parameter name (`args` or `e`) |

The dependency fallback must include the complete managed presentation runtime, including ReactiveUI dependencies. Microsoft reference files are inspected as metadata only; their bodies are neither read nor executed. The runtime proof loads the genuine-compiled caller into a private RPF context, verifies its implementation owner and hash, and checks binary continuity. Its default value-type argument is a continuity control, not a native WPF behavior oracle.

See the [validation record](../../docs/validation/dependency-object-notification-parameter/README.md) for guarded receipts and limitations.
