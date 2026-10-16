# Dispatcher operation event validation

`Shared/Caller.cs` is the same physical source for the genuine WPF-reference and local RPF SDK projects. Nullable warnings are errors. It was frozen before implementation; the old SDK reports four missing-event errors, and the unchanged genuine binary fails on the old RPF event accessor. Its healthy control already succeeds before the change.

From the repository root, with .NET and the WindowsDesktop reference pack available:

```sh
dotnet build validation/DispatcherOperationEvents/Genuine/Genuine.csproj -c Release -warnaserror
dotnet build validation/DispatcherOperationEvents/SourceSdk/SourceSdk.csproj -c Release -warnaserror -p:RpfRuntimeDirectory=/absolute/path/to/coherent/products -p:RPFCompilerPath=/absolute/path/to/RPF.Xaml.Compiler.dll

dotnet run --project validation/DispatcherOperationEvents/Metadata/Metadata.csproj -c Release -- /absolute/path/to/coherent/products /absolute/path/to/WindowsDesktop/ref/net10.0 /absolute/path/to/NETCore/ref/net10.0

dotnet run --project validation/DispatcherOperationEvents/Measurements/Measurements.csproj -c Release -p:ProductDirectory=/absolute/path/to/coherent/products
dotnet run --project validation/DispatcherOperationEvents/Lifetime/Lifetime.csproj -c Release -p:ProductDirectory=/absolute/path/to/coherent/products
```

Metadata inspection uses public reference declarations and metadata only. `Tools` compares the selected event/accessor projections and paired allocation receipts. It does not execute Microsoft reference assemblies. Measurements cache callbacks/handlers and warm 20,000 operations before 200,000 measured iterations; the lifetime probe holds the real dispatcher thread and task alive through positive and collection controls.

The WindowsBase tests cover actual dispatch, faults, physical foreign-thread abort, reentrant subscriptions, shutdown cleanup, terminal-before-task latches, and bounded overlapping subscription races. Friend-access latches override existing internal completion methods. No product test hooks are added; overlap stress does not prove every possible instruction interleaving.
