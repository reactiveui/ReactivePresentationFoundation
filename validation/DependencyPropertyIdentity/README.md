# Dependency-property identity callers

The same physical `Genuine/IdentityCalls.cs` builds against genuine Microsoft
WPF public references and through the local RPF SDK. It checks registration and
owner identity, validator-independent type queries, diagnostic overrides and
allocation controls. The C# observer runs either binary in a private RPF context.

```sh
dotnet build validation/DependencyPropertyIdentity/Genuine/Identity.ReferenceFixture.csproj -c Release
dotnet build validation/DependencyPropertyIdentity/Observer/Identity.Observer.csproj -c Release
dotnet build validation/DependencyPropertyIdentity/SourceSdk/Identity.SourceSdk.csproj -c Release -p:RpfRuntimeDirectory=/absolute/tested/runtime -p:RPFCompilerPath=/absolute/compiler/RPF.Xaml.Compiler.dll
dotnet run --project validation/DependencyPropertyIdentity/Observer/Identity.Observer.csproj -c Release -- /absolute/tested/runtime /absolute/Identity.ReferenceFixture.dll Index
```

Use a coherent runtime containing the six RPF product families and their managed
dependencies. Other entries are `Common`, `TypeOnly`, `Representations`, and
`Measure` followed by a measurement name from the shared source. The observer
returns a nonzero exit for missing members or failed markers. Baseline missing
measurements are exceptions, not zero-allocation observations.

See [the guide](../../docs/dependency-property-identities.md) and
[current validation](../../docs/validation/dependency-property-identities/root/README.md)
for scope, exact products and platform limits. No native WPF implementation
body is inspected or executed by these Linux fixtures.
