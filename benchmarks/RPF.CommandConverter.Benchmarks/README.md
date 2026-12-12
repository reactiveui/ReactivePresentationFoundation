# Command conversion benchmarks

`CommandConverterBenchmarks` measures the entry points of `CommandConverter` (a standard name, a standard name with its owner type, the field and the property of a registered custom owner) and `RegisterIdenticalManifest`, which registers an identical XAML namespace manifest again. That call builds the manifest from the listed types (`XamlSchemaTypeRegistry.BuildManifest`, which checks the namespace of each type) and compares it with the published one. The manifests are the types of `System.Collections.Generic` (26 types), `System.Threading` and `System` of the base class library.

```sh
dotnet build benchmarks/RPF.CommandConverter.Benchmarks -c Release -f net10.0
dotnet benchmarks/RPF.CommandConverter.Benchmarks/bin/Release/net10.0/RPF.CommandConverter.Benchmarks.dll --inProcess --filter '*'
```

Use `-f net11.0` for the second runtime; BenchmarkDotNet has no `net11.0` moniker, so the run is `--inProcess`.

## Results

The change: `BuildManifest` checks `Type.Namespace` first and reads the namespace of the outermost declaring type only when that differs, because Native AOT reports an empty `Type.Namespace` for a type nested in a nested type. Baseline and change were built from the same tree (only `XamlSchemaTypeRegistry.cs` differs) and run in the same session with `--inProcess` on Linux x64 (4 logical CPUs, other builds running on the machine), SDK 11.0.101, Release, .NET 10.0.16 and .NET 11.0.1. Mean with the 99.9% error of the mean.

| Runtime | Manifest | Baseline | Change | Result |
| --- | --- | ---: | ---: | --- |
| net10.0 | `System` | 11,619.5 ns +/- 160.1 | 12,182.7 ns +/- 243.3 | inconclusive (the intervals are close; 4.8% apart) |
| net10.0 | `System.Collections.Generic` | 949.8 ns +/- 17.3 | 937.7 ns +/- 18.5 | inconclusive |
| net10.0 | `System.Threading` | 7,775.4 ns +/- 151.1 | 7,958.8 ns +/- 153.2 | inconclusive |
| net11.0 | `System` | 12,423.2 ns +/- 244.2 | 12,125.9 ns +/- 239.3 | inconclusive |
| net11.0 | `System.Collections.Generic` | 946.3 ns +/- 18.3 | 927.7 ns +/- 16.2 | inconclusive |
| net11.0 | `System.Threading` | 8,702.1 ns +/- 171.0 | 8,561.1 ns +/- 164.4 | inconclusive |

Allocations are identical (10,023 B, 776 B and 5,651 B per call). The conversion cases are unchanged code (about 7 to 12 ns for a standard name without allocation, 36 to 38 ns and 96 B with an owner type, about 175 to 185 ns and 216 B for a custom owner). A first variant that always walked `DeclaringType` was 4 to 6% slower on the namespaces with many nested types, which is why the namespace is read from the type first. No allocation trace (EventPipe `GcVerbose`) or CPU profile was taken: the change adds no allocation and runs once per namespace at the first lookup.

Verified on Linux. Not verified on Windows or macOS.
