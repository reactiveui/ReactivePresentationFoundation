# DependencyObject equality contract callers

The genuine and source-SDK projects compile the same `Shared/EqualityCalls.cs`.
It exercises identity, reference-key membership through real property writes,
public construction, declared final slots and independent-thread identity. The
same genuine binary also measures warmed equality, hash, construction and a
positive allocation control. It never executes Microsoft reference stubs.

```sh
dotnet build validation/DependencyObjectEquality/Genuine/Genuine.csproj -c Release
dotnet build validation/DependencyObjectEquality/SourceSdk/SourceSdk.csproj -c Release \
  -p:CandidateRuntimeDirectory=/absolute/path/to/coherent/products \
  -p:RPFCompilerPath=/absolute/path/to/RPF.Xaml.Compiler.dll
```

The negative projects compile the identical `NegativeShared/Caller.cs`. Genuine
WPF rejects both overrides with CS0239. The old RPF SDK wrongly admitted them;
the repaired SDK must produce the same two CS0239 diagnostics. This is a deliberate
negative compilation gate, not an expected successful project build.

```sh
dotnet build validation/DependencyObjectEquality/NegativeGenuine/NegativeGenuine.csproj -c Release
dotnet build validation/DependencyObjectEquality/NegativeSdk/NegativeSdk.csproj -c Release \
  -p:CandidateRuntimeDirectory=/absolute/path/to/coherent/products \
  -p:RPFCompilerPath=/absolute/path/to/RPF.Xaml.Compiler.dll
```

Both SDK fixtures import the actual RPF props/targets. Nullable analysis and
warnings-as-errors are enabled without caller warning suppression. See
[the receipt](../../docs/validation/dependency-object-equality/README.md) for the
bounded evidence and platform limits.

Run the genuine binary against a coherent RPF closure using the C# observer:

```sh
dotnet run --project validation/DependencyObjectEquality/Observer/Observer.csproj -c Release -- \
  /absolute/path/to/coherent/products \
  /absolute/path/to/frozen/Genuine.dll
```

The observer loads the supplied runtime in a private assembly context and prints
actual identity/shape outcomes and owner-thread allocations. Its source is
identical to the observer used for the recorded before/after measurements.
