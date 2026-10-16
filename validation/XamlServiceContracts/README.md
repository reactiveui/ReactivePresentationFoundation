# Canonical XAML service consumer

`Shared/Calls.cs` is an ordinary user `IServiceProvider`, four service implementations and an open custom `MarkupExtension`. `Calls.Exchange()` returns31 after real type/root/target/property/URI exchange; `HealthyControl.Run()` is an independent existing-framework control. The source is identical to the frozen executed caller (SHA1931b22a771c2a62636585f51897137d8480af4067ac4e711e4dd88bc3bedcc8).

From the repository root, provide the full path to a coherent RPF product directory:

```sh
dotnet build validation/XamlServiceContracts/Genuine/Genuine.csproj -c Release
dotnet build validation/XamlServiceContracts/SourceSdk/SourceSdk.csproj -c Release -p:CandidateRuntimeDirectory=/absolute/products
```

Both projects compile the same physical `Shared/Calls.cs` with nullable warnings as errors and normal SDK analyzers. The SDK project defaults to this repository's full XAML compiler DLL and six explicit `Private=false` runtime references. No Windows UI executes in the genuine build; it reads installed WindowsDesktop public references.

Execute the resulting genuine or SDK library through the existing `WpfCompatibilityHost.Run(fixturePath, "XamlServiceContracts.Calls", "Exchange")` in an isolated application directory containing its coherent RPF closure and host dependencies. A return value31 is the consumer success marker. These fixture libraries have no standalone executable entrypoint.

`Probe` adds a bounded physical-thread exchange and real user-provider/extension/root/target/property ownership controls. Build with `-p:CompatibilityLibraryPath=/absolute/RPF.Wpf.Compatibility.dll`, stage the normal four probe entry files plus that DLL and the coherent RPF closure, then run `dotnet ServiceProbe.dll /absolute/Genuine.dll /new/output.json`. The positive owner holds all five objects; after releasing it, all five weak references must clear. This is user-service interoperability, not a framework parser or dispatcher implementation test.

`BodyAudit` needs installed Mono.Cecil0.11.6 via `-p:CecilLibraryPath=/absolute/Mono.Cecil.dll`. It accepts own before/after System.Xaml DLLs and genuine public System.Xaml reference metadata; it rejects Microsoft reference paths for its own-body inputs. `suite WB.trx PF.trx Skia.trx` validates every test outcome and counters. `Metadata` needs a compatible .NET10 MetadataLoadContext compile reference via `-p:MetadataLoadContextLibraryPath=/absolute/System.Reflection.MetadataLoadContext.dll`; its CLI takes WindowsDesktop-reference directory, core-reference directory, that library path, a new output file and optional candidate System.Xaml DLL. It reads public/protected definitions only. These audit tools require installed pinned libraries/reference paths; they are not a general SDK deployment dependency.

Published project paths are portable transport from the executed isolated projects: the SDK repository/compiler defaults are relative, the helper compile items are explicit under this directory's settings, and metadata dependency paths are parameters. Original executed caller/actors and project hashes are recorded separately; moving a project may change its build identity. Keep the caller source unchanged when reproducing before/after diagnostics.
