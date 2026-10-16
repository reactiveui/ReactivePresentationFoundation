# Portable callback compatibility fixture

`Shared/Caller.cs` is a single physical source file compiled unchanged by both `Genuine/Genuine.csproj` (the pinned public WPF .NET 10 reference pack) and `SourceSdk/SourceSdk.csproj` (the repository's actual RPF SDK). It uses only WPF APIs. No Microsoft implementation or reference assembly is executed: `Observer` runs the resulting caller through `WpfCompatibilityHost` with private RPF products, requiring the exact WindowsBase implementation path/hash and a nondefault load context. `Control` separately loads an ordinary PresentationFramework control.

From the repository root, with the normal .NET setup loaded:

```sh
dotnet build validation/DispatcherOperationCallback/Genuine/Genuine.csproj -c Release -warnaserror
dotnet build validation/DispatcherOperationCallback/SourceSdk/SourceSdk.csproj -c Release -warnaserror -p:RpfRuntimeDirectory=/absolute/path/to/products -p:RPFCompilerPath=/absolute/path/to/RPF.Xaml.Compiler.dll
```

Build the tiny `Metadata`, `Compare`, `Observer`, `Measurements`, and `Lifetime` projects with their explicit public-reference/product directory arguments; commands and exit receipts are recorded in the linked evidence. The metadata program reads public/protected reference declarations, not Microsoft method bodies. `Compare` requires exact delegate metadata and exactly one added facade forwarder. Probe processes report their loaded product path and SHA-256.

Call `Observer.dll <caller.dll> DispatcherOperationCallbackFixture.Caller <method> <output-directory>` for `Control`, `StandardDelegateControl`, `Direct`, `Queued`, `Abort`, and `AsyncDelegateRuntime`. Success requires marker 31, unchanged fixture bytes, and the expected private WindowsBase. The last two delegate runtime probes deliberately check the available CLR's `PlatformNotSupportedException`, with an ordinary generated delegate as the independent control. The operational dispatcher queue is tested separately.

`Lifetime` keeps the real owner thread and dispatcher alive during forced managed collections. It first proves pending ownership, then requires callback/target/argument release after success, fault, abort, or shutdown; finally it requires operation collection while the public task remains held. These checks do not claim native resource or total-process memory coverage.

See [the guarded result record](../../docs/validation/dispatcher-operation-callback/README.md) for exact source epochs, original failing receipts, products, and limitations.

The audit host projects `Metadata` and `Compare` target `net11.0` to match the installed SDK metadata-loader version; runtime fixtures and probes target `net10.0`. `Metadata.dll <products>` uses the explicitly pinned public 10.0.13 reference locations in its source. `Compare.dll <metadata.jsonl> <before-TypeForwarders.cs> <current-TypeForwarders.cs> <before-WindowsBase.dll> <after-WindowsBase.dll>` compares raw delegate contracts and all authored/emitted forwarding identities, including nested scopes. These audit hosts are not product dependencies.
