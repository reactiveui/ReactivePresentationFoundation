# NameScope compatibility observer

The genuine fixture compiles with the WPF reference pack. It contains ordinary WPF calls, including derivation from `NameScope`, collection interface access, attached scope services, and framework registration through a child element. It does not use RPF-only extensions.

```sh
dotnet build benchmarks/NameScopes/Genuine/NameScopes.ReferenceFixture.csproj -c Release
dotnet build benchmarks/NameScopes/Observer/NameScopes.Observer.csproj -c Release
dotnet run --project benchmarks/NameScopes/Observer -c Release -- \
  /absolute/path/to/isolated-runtime \
  /absolute/path/to/NameScopes.ReferenceFixture.dll Dictionary
```

Run `Dictionary`, `Attached`, `CreateElement`, and `CreateScope` separately in fresh processes. The first two return marker 31 on success. The observer loads the products in a private collectible load context, records their actual locations and SHA-256 hashes, and checks the fixture's bytes remain unchanged. It does not execute Microsoft implementation assemblies.

`CreateElement` and `CreateScope` measure 4,096 warmed constructions and report thread allocation, collections, and elapsed ticks. Construction data is diagnostic; it is not a native-WPF timing comparison. The same genuine fixture/observer binary can be used before and after a product change. Unsupported old-baseline cases report their exception and exit 2, rather than reporting an apparent zero-cost improvement.

Build the fixture on Linux with the installed WindowsDesktop reference pack and `EnableWindowsTargeting`; its execution host depends only on .NET, not the WindowsDesktop shared framework. The isolated runtime must include the WindowsBase facade, the RPF WindowsBase engine, System.Xaml, PresentationCore, PresentationFramework and their real managed dependencies.

The separate `Operations` observer measures warmed `element-read`, `element-register-remove`, `scope-read`, and `scope-register-remove` cases using closed delegates to real API methods. Build and run it with the same two runtime/fixture paths and a case name. Its binary was frozen once and run unchanged against both closures. The allocation observations are separate from type presence and functional markers.

`DashboardReference` links the actual `ControlCatalog.NameScopes.cs` sample source into a genuine WPF-reference project. Its small host supplies the catalog's generated stack field and root registration, then checks two independent catalogs and source swap/restoration. Run that fixture's `Dictionary` wrapper with the original observer. This checks canonical source binding without changing the application's SDK or relying on RPF-only control APIs; complete source-SDK Dashboard and visual validation are additional integration gates.

`NullableCompatibility` preserves an ordinary caller physically unchanged across genuine WPF and candidate builds, with `Nullable=enable` and warnings as errors. Build `Genuine/Genuine.csproj`, then `Candidate/Candidate.csproj` with `-p:CandidateRuntimeDirectory=/absolute/path/to/18-product-closure`. `GenuineInputs` and `CandidateInputs` repeat that comparison for nullable inputs and nested collection arguments. These are strict source-contract checks; runtime null validation remains covered by the existing behavioral actors.
