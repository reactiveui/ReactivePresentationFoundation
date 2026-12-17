# Fallback guard benchmarks

`FallbackGuardBenchmarks` measures the entry points that read the reflection fallback gates of the XAML schema, collection view and value serializer registries:

- `RegistryGates` reads `ReflectionFallbackEnabled` of the ten registries once. Each property is the conjunction of the general `RPF.ReflectionFallbackEnabled` switch, which is read from the runtime once and kept, and the switch of the registry, which is read on every call, so a read asks `AppContext.TryGetSwitch` once as it did before the general switch joined the gate.
- `SchemaMembers` builds a `XamlSchemaContext` and reads every member of a type and of a collection type, which asks the schema member, collection schema and collection method registries for each member.
- `ParseGraph` parses a small object graph with `XamlServices.Parse`, which goes through the reader, the writer and the registries end to end.

The change under measurement removes the ten `IL4000` suppressions of the registry switches: the registry properties are no longer feature guards, and each guarded call asks `XamlValueSerializerRegistry.ConverterReflectionFallbackEnabled && FallbackSwitchEnabled`, which the analyzer accepts as a check of the one remaining guard.

```sh
dotnet build benchmarks/RPF.FallbackGuard.Benchmarks -c Release -f net10.0
dotnet benchmarks/RPF.FallbackGuard.Benchmarks/bin/Release/net10.0/RPF.FallbackGuard.Benchmarks.dll --inProcess --filter '*'
```

Use `-f net11.0` for the second runtime; BenchmarkDotNet has no `net11.0` moniker, so the run is `--inProcess`. The baseline is the same project built from the tree before the change (the benchmark uses only public API, so it builds against both).

## Results

Baseline (HEAD 87c50900 built in a separate copy) and change run interleaved in one session with `--inProcess` on Linux x64 (4 logical CPUs, nothing else of mine running), SDK 11.0.101, Release, .NET 10.0.16 and .NET 11.0.1, two rounds per runtime in the order baseline, change, baseline, change. Mean with the 99.9% error of the mean (the half of the confidence interval), in nanoseconds. The earlier version of the change, which read both switches from the runtime on every gate, measured 620.1 +/- 17.9 on `net10.0` and 686.3 +/- 13.7 on `net11.0` for `RegistryGates` against a baseline of 319.2 +/- 8.5 and 355.0 +/- 7.1.

| Runtime | Case | Baseline round 1 | Change round 1 | Baseline round 2 | Change round 2 | Result |
| --- | --- | ---: | ---: | ---: | ---: | --- |
| net10.0 | `RegistryGates` | 312.1 +/- 4.5 | 317.5 +/- 3.5 | 301.7 +/- 4.6 | 307.0 +/- 3.8 | inconclusive (intervals overlap; +5 ns for ten gates in both rounds) |
| net10.0 | `SchemaMembers` | 20,117 +/- 890 | 20,322 +/- 860 | 19,837 +/- 858 | 21,562 +/- 1,101 | inconclusive |
| net10.0 | `ParseGraph` | 482,749 +/- 8,449 | 491,619 +/- 9,636 | 452,075 +/- 8,360 | 438,438 +/- 8,655 | inconclusive |
| net11.0 | `RegistryGates` | 345.2 +/- 3.8 | 360.9 +/- 7.0 | 338.9 +/- 5.7 | 346.6 +/- 4.8 | round 1 slower by 15.7 ns for ten gates (intervals do not overlap), round 2 inconclusive (intervals overlap, +7.7 ns); at most about 1.6 ns per gate, no longer the 2.0 times of the uncached change |
| net11.0 | `SchemaMembers` | 35,568 +/- 710 | 34,207 +/- 675 | 20,450 +/- 946 | 19,669 +/- 917 | inconclusive; round 1 of the baseline and the change was disturbed by the machine, the same runs are about 15,000 ns slower than round 2 |
| net11.0 | `ParseGraph` | 488,359 +/- 9,675 | 450,390 +/- 4,295 | 431,903 +/- 8,622 | 474,863 +/- 25,684 | inconclusive (the two rounds disagree in sign) |

The gate costs what it cost before the general switch joined it: the general switch is a volatile read of a static field and the registry switch is the one `AppContext.TryGetSwitch` of the baseline. The end-to-end cases do not show a difference above the noise. Under a trimmed or Native AOT publish both switches are substituted by constants and the gate costs nothing. The gate reads allocate nothing (`ReflectionFallbackGeneralSwitchTests.RegistryGatesDoNotAllocate` checks the thread allocation counter after warm-up). No EventPipe `GcVerbose` trace and no CPU profile were taken: the change adds a static read and no allocation, so there is no allocation to attribute.

The cost of the cache is a behavior: `RPF.ReflectionFallbackEnabled` is read once, so a later `AppContext.SetSwitch` of it is not seen (see the type registration document). The tests change it through `ReflectionFallbackCacheIsolation.SetSwitch`, which forgets the cached value.

Verified on Linux. Not verified on Windows or macOS.
