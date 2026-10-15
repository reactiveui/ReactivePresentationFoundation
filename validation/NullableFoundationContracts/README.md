# Canonical nullable foundation contracts

These pure C# fixtures preserve the exact same source between genuine WPF reference compilation and compilation against a frozen RPF runtime. Projects enable nullable analysis and treat warnings as errors. No warning is disabled or suppressed. The two sources are independent: `Shared/Caller.cs` is the originally confirmed eight-diagnostic fixture; `DerivedShared/Caller.cs` covers ten additional virtual-chain cases and was frozen before product edits.

```sh
dotnet build validation/NullableFoundationContracts/Genuine/Genuine.csproj -c Release -warnaserror
dotnet build validation/NullableFoundationContracts/DerivedGenuine/DerivedGenuine.csproj -c Release -warnaserror
dotnet build validation/NullableFoundationContracts/Candidate/Candidate.csproj -c Release -p:CandidateRuntimeDirectory=/absolute/frozen/products -warnaserror
dotnet build validation/NullableFoundationContracts/DerivedCandidate/DerivedCandidate.csproj -c Release -p:CandidateRuntimeDirectory=/absolute/frozen/products -warnaserror
```

The candidate directory supplies six actual runtime families: `RPF.Core`, `RPF.WindowsBase`, `WindowsBase`, `PresentationCore`, `PresentationFramework` and `System.Xaml`. Preserve its DLL/PDB/XML identities and the unchanged fixture hashes before/after. The candidate projects use explicit frozen references so a neighboring product rebuild cannot silently substitute different declarations.

The metadata/body tool uses `MetadataLoadContext` and Roslyn from the repository's pinned .NET SDK; it has no new NuGet dependency and is not a product runtime dependency. Its target follows this repository's .NET 11 toolchain requirement. It reads public/protected WPF declarations only, never Microsoft method bodies or execution-loads Microsoft target assemblies.

```sh
dotnet build validation/NullableFoundationContracts/Audit/Audit.csproj -c Release -warnaserror
dotnet validation/NullableFoundationContracts/Audit/bin/Release/net11.0/Audit.dll metadata /path/to/WPF/ref/net10.0 /path/to/NETCore/ref/net10.0 /absolute/frozen/products /new/selected-metadata.json
dotnet validation/NullableFoundationContracts/Audit/bin/Release/net11.0/Audit.dll bodies /before/source/root /after/source/root /path/to/owned-source-paths.txt /new/body-tokens.json
```

The metadata mode compares nullable state trees for 17 selected method/accessor rows. It allows an inherited candidate method and records declaration owners, so success does not certify exact declared placement. Missing/ambiguous selected methods fail. The body mode compares own-source method/accessor bodies and initializer token sequences, ignoring trivia and directives; it does not compare IL, changed annotations or Microsoft implementations. Outputs must be fresh paths.

Canonical annotation equality is only one gate. Runtime regression actors must use a coherent frozen product closure. Reusing unchanged test actors is appropriate for this annotation-only change because CLR signatures and runtime code remain unchanged; preserve actor identities and distinguish replayed tests from freshly compiled tests. Root integration with newer foundations requires its own coherent build and checks.

See [the feature guide](../../docs/nullable-wpf-contracts.md) for the scope, remaining debt and runtime-null semantics.
