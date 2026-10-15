# Current-value compatibility callers

`Shared/PublicCalls.cs` is compiled unchanged against genuine WPF reference assemblies and through the actual RPF SDK. The private `Observer` loads either caller over a selected coherent RPF runtime on Linux. Both builds enable nullable checking and treat warnings as errors.

The marker methods cover raw local, style and default sources, null/default-equal values, clone variants and retained one-time binding identity. `ExistingLocalControl` proves the existing API path. Animation-base and coercion-failure methods record observations without asserting native edge behavior that has not been executed on Windows.

`Measure` keeps argument boxes and setup outside the allocation interval. `first-modifier-N` measures one request on a fresh owner with exactly N raw local assignments, after warming the same code on another owner. `warm-replacement` measures 4,096 current-value replacements on one initialized owner. Construction, warmed reads and a 4,096-byte allocation control are measured separately. Ticks are diagnostic.

```sh
dotnet build validation/DependencyCurrentValues/Genuine/CurrentValues.Genuine.csproj -c Release
dotnet build validation/DependencyCurrentValues/Observer/CurrentValues.Observer.csproj -c Release
dotnet run --project validation/DependencyCurrentValues/Observer/CurrentValues.Observer.csproj -c Release -- /absolute/runtime /absolute/CurrentValues.Genuine.dll LocalSourcePreserved
dotnet build validation/DependencyCurrentValues/SourceSdk/CurrentValues.SourceSdk.csproj -c Release -p:RpfRuntimeDirectory=/absolute/runtime -p:RPFCompilerPath=/absolute/RPF.Xaml.Compiler.dll
```

`Contracts` compares the existing RPF public/protected declarations, recursive nullable positions and `DependencyObject` fields using metadata-only loading. It does not read Microsoft bodies or claim all pre-existing RPF declarations already match WPF. Arguments: WPF reference directory, .NET reference directory, before-products directory, after-products directory and a new output JSON path.

`Cold` compiles once against the frozen RPF baseline. The same observer loads that unchanged DLL over each runtime. Each invocation registers the properties and prepares raw locals before measuring its first `SetCurrentValue` request in that process; it does not warm current-value code on another owner. It also records the managed sizes of two private RPF stack structures after the allocation interval. These are layout diagnostics, not additional heap allocations.

`Evidence` aggregates the retained JSON observations, test-report counters and SHA-256 guards. It requires the original ignored artifacts and writes a new summary file, without changing the observations:

```sh
dotnet run --project validation/DependencyCurrentValues/Evidence/CurrentValues.Evidence.csproj -c Release -- /absolute/worktree /absolute/new-summary.json
```

`PendingShared/PublicCalls.cs` is the unchanged physical diagnostic for initial installed binding getter/converter/validator reentry and the distinct pre-installation admission observation. `PendingGenuine` and `PendingSourceSdk` compile it against genuine references and the actual SDK; `PendingObserver` loads the original binaries over the selected coherent runtime. `RevisionEvidence` validates those observations in addition to the original marker callers and test counters.

`FailureShared` and `RetirementShared` contain unchanged canonical callers for callback failure before raw acceptance and source retirement. Their genuine-reference and actual SDK projects use the same physical source. RPF-only probes cover existing template-layer helpers separately because the canonical template factory APIs remain incomplete.

The [acceptance-boundary evidence](../../docs/validation/dependency-current-values-boundaries/README.md) records the final isolated implementation; the [current root integration](../../docs/validation/dependency-current-values-root/README.md) checks its composition with published API repairs. [Revised installed-expression evidence](../../docs/validation/dependency-current-values-revision/README.md) and [original P1 evidence](../../docs/validation/dependency-current-values/README.md) remain historical records.
