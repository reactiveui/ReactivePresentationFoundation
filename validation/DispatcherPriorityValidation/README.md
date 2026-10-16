# Dispatcher priority validation fixture

`Shared/Caller.cs` remains the frozen physical source used by both genuine WPF-reference and local RPF SDK projects. Its original genuine binary is retained unchanged for the before/after run. The old SDK reports three missing-member errors; the old runtime fails the exact WPF `ValidatePriority` member reference while its healthy control succeeds.

With the coherent six-family products, compatibility loader and .NET reference packs available, run from the repository root:

```sh
dotnet build validation/DispatcherPriorityValidation/Genuine/Genuine.csproj -c Release -warnaserror
dotnet build validation/DispatcherPriorityValidation/SourceSdk/SourceSdk.csproj -c Release -warnaserror -p:RpfRuntimeDirectory=/absolute/products -p:RPFCompilerPath=/absolute/RPF.Xaml.Compiler.dll

dotnet run --project validation/DispatcherPriorityValidation/Metadata/Metadata.csproj -c Release -- /absolute/products
dotnet run --project validation/DispatcherPriorityValidation/Compare/Compare.csproj -c Release -- /absolute/before-metadata.jsonl /absolute/after-metadata.jsonl

dotnet run --project validation/DispatcherPriorityValidation/Measurements/Measurements.csproj -c Release -p:ProductDirectory=/absolute/products
```

The metadata tool defaults to WindowsDesktop and NETCore reference packs 10.0.13 under `/workspace/toolchains/nuget`; adjust those two declared paths for another installation. It inspects public/protected Microsoft declarations and own RPF fields, never Microsoft bodies. The comparator preserves raw metadata and normalizes only the selected method's exact compiler `NullableContext(0)` carrier; all effective nullable states and noncompiler attributes must match.

Build `Observer/Observer.csproj` with `-p:CompatibilityDirectory=/absolute/loader-directory`, then stage its three output files, `RPF.Wpf.Compatibility.dll`, the coherent six product DLLs and the original `Genuine.dll` in one runtime directory. Run:

```sh
dotnet /absolute/runtime/Observer.dll /absolute/runtime/Genuine.dll DispatcherNextFoundationPlan.Caller Control /absolute/new-control-output
dotnet /absolute/runtime/Observer.dll /absolute/runtime/Genuine.dll DispatcherNextFoundationPlan.Caller Validate /absolute/new-validation-output
```

The observer requires the exact actual WindowsBase path/hash in a private load context and an unchanged fixture hash. A pure static WindowsBase call need not load PresentationFramework. The separately retained healthy control also verifies real PresentationFramework loading through the older generic host.

The allocation probe warms 20,000 calls, measures 200,000 calls across all eleven accepted numeric levels, and requires exactly zero bytes plus a positive 24-byte object-allocation control. Its timing is diagnostic only; the old API is absent, so no before-method performance comparison is invented.
