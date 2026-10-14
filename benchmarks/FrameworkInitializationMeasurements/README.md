# Framework initialization measurements

This bounded .NET 10 console tool measures managed allocations and elapsed ticks for retained constructors, Panel collection operations and cached layout. It writes one JSON receipt with observations and exact loaded managed-module identities. It does not measure displayed frames, native rendering or whole-application memory.

From the repository root, supply an absolute source checkout path containing the explicit initialization contracts:

```sh
dotnet restore benchmarks/FrameworkInitializationMeasurements/FrameworkInitializationMeasurements.csproj -p:RpfSourceRoot=/absolute/path/to/rpf
dotnet build benchmarks/FrameworkInitializationMeasurements/FrameworkInitializationMeasurements.csproj -c Release --no-restore -p:RpfSourceRoot=/absolute/path/to/rpf -p:TargetFrameworks=net10.0
dotnet benchmarks/FrameworkInitializationMeasurements/bin/Release/net10.0/FrameworkInitializationMeasurements.dll /absolute/path/to/fresh-result.json
```

Use a fresh output path for each process. For comparisons, build each source revision in a separate checkout and output bundle, then run several fresh processes after builds and other measurements finish. Keep original JSON, complete strict build logs, source guards and deployed module hashes. Do not overwrite frozen reports or infer that a source checkout hash identifies an unverified binary.

The tool warms ContentControl construction, collection insertion and layout before measurement. Arrays and collection inputs are created before their relevant intervals and retained through the receipt. It constructs 4,096 Visuals and ContentControls, adds/removes 4,096 independent children, clears 512 independent collections of eight siblings, separately measures cold Panel construction and first Children access, and repeats 100,000 cached measurements. Allocation deltas use the owner thread’s managed allocation counter; elapsed ticks use Stopwatch. Membership and initialized counts are observed after operations; callback/reentry/error correctness comes from the separate test suite.

The receipt’s ownership revision field width is not a reference-object size measurement. Constructor allocation deltas can include alignment and inherited state. A baseline without automatic initialization has different behavior; a lower allocation is not automatically an equivalent-behavior improvement. Small elapsed samples do not establish a general speedup.

The [published comparison](../../docs/framework-initialization-allocation.md) retains nine earlier Linux observations with their own exact source/binary identities. It does not claim the current candidate’s full target-framework matrix, visual sample, Windows/macOS validation or WPF parity.
