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

## Registered command owners, Windows x64, 22 December 2026

BenchmarkDotNet in-process Release, concurrent workstation GC, six warmups and 18 measured
iterations. Run the `*RegisteredCommandBenchmarks*` filter on net10.0 and net11.0.
Setup resets the registry's cached switch and checks that reflection fallback is off.
The measurements compare 81f8412f with the exception correction on the same host.
Values are nanoseconds per conversion with 99.9% confidence interval half-widths.

| Runtime | Case | Before | After |
| --- | --- | ---: | ---: |
| .NET 10 | Registered property | 39.38 ± 0.498 | 40.68 ± 0.477 |
| .NET 10 | Unregistered owner | 1424.85 ± 12.723 | 1478.99 ± 10.270 |
| .NET 11 | Registered property | 38.02 ± 0.505 | 39.86 ± 0.785 |
| .NET 11 | Unregistered owner | 1396.89 ± 6.032 | 1450.67 ± 7.711 |

The changed runs were slower for both cases. The successful path retains a weak table
lookup and a property read. The failure path retains the registration hint and now throws
the WPF exception type. The compatibility correction motivates retaining the change.

Separate EventPipe runs exercised 300,000 pairs of property and missing-owner conversions.
CPU counts are sampled stacks containing CommandConverter or XamlStaticMemberRegistry
and samples with a matching leaf. GcVerbose values are sampled bytes in the owner lookup
(GetRegisteredType before, GetCommandOwner after) and in ConvertFrom. The counts exclude
stacks outside those classes. Timings above were collected with profilers off.

| Runtime | Version | CPU inclusive / self | Owner string | Owner SByte[] | Exception | ConvertFrom string |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| .NET 10 | Before | 366 / 1 | 117783816 | 76091008 | 55003304 | 3726896 |
| .NET 10 | After | 378 / 0 | 95616448 | 112444360 | 36134728 | 4146256 |
| .NET 11 | Before | 407 / 172 | 116719280 | 80785920 | 55642944 | 6601728 |
| .NET 11 | After | 425 / 179 | 96780336 | 117666224 | 35285456 | 6177424 |

The refusal allocates an exception and owner-specific message on each call. Sharing an
exception would reuse mutable stack information. Dropping the message would lose the
registration instructions. The converter also materializes the qualified name components
for the string-based resolver and member lookup. Allocation ticks are samples and cannot
establish exact per-call sizes or prove an allocation reduction.
