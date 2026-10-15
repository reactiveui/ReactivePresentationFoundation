# Dispatcher operation measurements

This C# console application measures cached-action queue-and-pump allocations. Its optional fixture is compiled against Microsoft's public WPF reference assemblies, then loaded in a private context against RPF's actual implementation and WindowsBase forwarding facade. It checks typed results, the owner identity, the typed/base task identity, the awaiter, and the canonical numeric completion status.

Build the observer against an already-built RPF WindowsBase directory:

```sh
dotnet build benchmarks/DispatcherOperations.Measurements/DispatcherOperations.Measurements.csproj -c Release
dotnet build benchmarks/DispatcherOperations.Measurements/Genuine/GenuineOperations.csproj -c Release
```

`ReferenceDirectory` can select a frozen product directory instead. To compare immutable versions, copy the same built observer files into separate runtime directories containing the selected six RPF assembly families (`RPF.Core`, `RPF.WindowsBase`, `WindowsBase`, `PresentationCore`, `PresentationFramework`, `System.Xaml`). Keep the fixture DLL identical between runs. The host needs only the .NET runtime on Linux; its runtime configuration does not request the Microsoft Windows Desktop runtime.

```sh
dotnet /absolute/runtime/DispatcherOperations.Measurements.dll
dotnet /absolute/runtime/DispatcherOperations.Measurements.dll /absolute/GenuineOperations.dll
dotnet /absolute/runtime/DispatcherOperations.Measurements.dll /absolute/GenuineOperations.dll measure
```

The final command measures cached integer-returning callbacks. Each scenario warms up 20,000 operations and measures 200,000 queue-and-pump operations on the owner thread. Integer returns pass through WPF's protected `object InvokeDelegateCore()` signature and therefore include result boxing. Callback delegates are cached outside the measured loop. The generic fixture receives a bound `Action` for RPF's `Pump`; it does not use reflection in the measured loop.

Outputs include total and per-operation allocation, elapsed timestamp ticks, and timestamp frequency. Queue capacity is warmed. These small cases do not establish native WPF speed or whole-application performance; compare allocation counts separately from timings on a shared build host. Unsupported baseline generic calls must remain recorded as missing APIs, never as zero-cost measurements.
