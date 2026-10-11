# Enum registration benchmarks

These benchmarks compare the two ways the runtime registration generator can register an enum, over 64 enums (`Enums.cs`, six members each):

- `ConversionRegistration` (baseline) is the previous generated call, `RuntimeTypeRegistration<TEnum>.RegisterConverter()`, which asks the .NET `TypeDescriptor` to register the type and so reaches `Enum.GetValues(Type)` (the `IL3050` source).
- `TypedValueTable` is the generated call now, `RuntimeEnumRegistration<TEnum>.Register(static () => new TEnum[] { ... })`, which records a typed value table in `RuntimeTypeRegistry` and does not register a type description.

Both variants run in the same binary (`RegistrationWorkload.cs`), so the baseline needs no second build.

## Running

```
dotnet build benchmarks/RPF.EnumRegistration.Benchmarks -c Release -f net10.0
dotnet benchmarks/RPF.EnumRegistration.Benchmarks/bin/Release/net10.0/RPF.EnumRegistration.Benchmarks.dll cold series 60
dotnet benchmarks/RPF.EnumRegistration.Benchmarks/bin/Release/net10.0/RPF.EnumRegistration.Benchmarks.dll --inProcess --filter '*'
```

Use `-f net11.0` for the second runtime. BenchmarkDotNet 0.15.8 has no `net11.0` moniker, so the warm run uses `--inProcess`.

- `cold series <runs>` starts a fresh process per sample, alternating the variants, and times the first registration of all 64 enums with `Stopwatch`. This is what a module initializer pays once at startup. It includes the JIT of the 64 generic instantiations.
- The BenchmarkDotNet run (warm) times the same 64 registrations after the types are already registered, which is the path of a repeated registration.

## Results

Linux x64 (Ubuntu 24.04, Intel Xeon with 4 logical CPUs, both build lanes held by the run), SDK 11.0.100, Release, runtimes .NET 10.0.15 and .NET 11.0.0 (RyuJIT x86-64-v4). Cold: 60 fresh processes per variant, mean with the 95% half-width of the mean.

| Runtime | Case | Cold first registration, 64 enums | Warm repeated registration, 64 enums (mean, 99.9% error) |
| --- | --- | --- | --- |
| net10.0 | `RegisterConverter()` (baseline) | 35.29 ms +/- 0.98 ms | 17.595 us +/- 0.336 us (ratio 1.00) |
| net10.0 | typed value table | 20.47 ms +/- 0.87 ms | 9.600 us +/- 0.190 us (ratio 0.55) |
| net11.0 | `RegisterConverter()` (baseline) | 30.72 ms +/- 0.76 ms | 17.390 us +/- 0.345 us (ratio 1.00) |
| net11.0 | typed value table | 15.78 ms +/- 0.40 ms | 9.926 us +/- 0.193 us (ratio 0.57) |

The intervals of baseline and typed table do not overlap on either runtime in either mode, so the typed table is faster in these measurements: about 14.8 ms (net10.0) and 14.9 ms (net11.0) less startup for 64 enums, about 0.23 ms per enum of JIT and registration work that no longer runs, and roughly 45% less time per repeated registration. Cold means are not comparable across runtimes beyond what the same-session pairs show.

## Limits

- The cold numbers include JIT. Under Native AOT there is no JIT, so the 15 ms saving need not carry over, and the Native AOT saving was not measured. The warm numbers are the closest figure for ahead-of-time code and still describe a repeated registration, not the first.
- Nothing here profiled CPU (no EventPipe `CpuSampling` or dotTrace trace) and no `GcVerbose` allocation trace was taken, so there is no sampled attribution of the difference and no claim about zero allocations. The typed table keeps one delegate per enum and builds the array only when a consumer reads it.
- One machine, one session; other agents' processes outside the build lanes may have used the CPUs, so absolute numbers vary between sessions. Only the pairs measured in the same session are compared.
- Windows and macOS were not run.

Verified on Linux. Not verified on Windows or macOS.
