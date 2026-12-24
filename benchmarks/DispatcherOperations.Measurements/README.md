# DispatcherOperations.Measurements

This measures the memory and time of queuing a delegate on the `Dispatcher` and running it. A helper library compiled against Microsoft's WPF reference assemblies checks that the typed results behave as WPF code expects.

## Run it

Build the program and the helper. Both target `net10.0`.

```sh
dotnet build benchmarks/DispatcherOperations.Measurements/DispatcherOperations.Measurements.csproj -c Release
dotnet build benchmarks/DispatcherOperations.Measurements/Genuine/GenuineOperations.csproj -c Release
```

Put the built program in a folder with the RPF `WindowsBase` runtime you want to test. Then run it with the helper and the `measure` mode.

```sh
dotnet /absolute/runtime/DispatcherOperations.Measurements.dll /absolute/GenuineOperations.dll measure
```

## What to look for

A regression is more allocated bytes or more elapsed ticks per queued operation. A failed result check is a bug.

See [measure performance](../../docs/contribute/measure-performance.md).
