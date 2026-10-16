# Dependency-property publication validation

The `Shared` fixture is compiled against pinned genuine WPF reference metadata
and the actual RPF SDK imports. Its source stays unchanged. A baseline SDK binary
runs against both private runtime closures; a fresh candidate SDK build verifies
current source compatibility. `StyleShared` uses canonical Style/Setter APIs to
exercise hidden lower-source binding updates. These Linux executions load RPF
implementations and are not native WPF behavior measurements.

`Observer` executes one method in a private collectible assembly context.
`Evidence` verifies observations, TRX counters, unchanged API/layout and allocation
contracts. `Measure` and `PriorityMeasure` report actual thread allocations and
CPU ticks; `TimingReport` summarizes five interleaved priority-correction batches.
Observer, Evidence and TimingReport are C# executables; fixture libraries compile with `dotnet build` and run through Observer.

`RpfDiagnostics`, `GetterDiagnostics`, `ProducerDiagnostics`, `ExpressionAdmission`
and `ExpressionAuthority` exercise existing RPF extension/private integration
paths. `PriorityRawExpressions` is an internal WindowsBase expression-protocol
fixture, not an installed FrameworkElement multi-binding fixture. In
`PriorityControls`, the two experimental simultaneous installed binding cases
expose the existing shared binding-slot limitation and are excluded from passing
gates; their failed observation is retained. The separate internal protocol
fixture covers hidden template raw and Unset admission.

The normal repository test projects contain the permanent behavioral assertions.
`FocusedTests` links a bounded early test set for diagnostic reproduction; use
the full repository tests for the final current-main gate. The guides and checked
records are in `docs/dependency-property-publication-authority.md` and
`docs/validation/dependency-refresh-authority`.

Typical source fixture build:

```sh
dotnet build validation/DependencyRefreshAuthority/SourceSdk/Refresh.SourceSdk.csproj \
  -c Release -m:1 -nr:false -p:UseSharedCompilation=false \
  -p:BuildProjectReferences=false -p:RpfRuntimeDirectory=/absolute/products \
  -p:RPFCompilerPath=/absolute/RPF.Xaml.Compiler.dll
```

`RpfRuntimeDirectory` must contain one coherent six-family DLL/PDB/XML closure. The Observer runtime directory also requires the matching managed/native dependencies from a normal test output.
Build products and runtime aliases are ignored artifacts. Frozen closures must
be copied into new output paths before overlays; never overwrite linked inputs.
