# Merged collection measurements

This genuine WPF-reference C# observer uses the same first binary on preserved RPF before/after runtimes. Each workload warms 256 times and then runs 16,384 operations, reporting elapsed ticks, timer frequency and actual thread allocations. Final collection contents and lookup identity must agree for success marker `31`.

Workloads measure getter delegate reads, `Collection<ResourceDictionary>` count/index reads, local and merged lookup, and an add/remove pair. Reflection only discovers the getter and creates a covariant object-return delegate during setup. The timed getter path therefore measures delegate invocation, not an inlined canonical getter. This deliberate setup adapter lets ordinary operations run on the old incorrect ABI; the separate validation fixture calls the canonical getter directly and fails on that baseline.

```sh
dotnet build benchmarks/ResourceDictionaryCollections.Measurements/ResourceDictionaryCollections.Measurements.csproj -c Release -warnaserror
dotnet /path/to/runtime/DecoratorRecovery.PortableHost.dll /path/to/runtime/ResourceDictionaryCollections.Measurements.dll ResourceDictionaryCollections.Measurements.PublicCalls Ordinary /new/output/measure
```

Stage the same observer and compatibility host with each frozen product closure. Retain observer/source/product hashes and require its actual private-context runtime identity. The baseline records 0 B/op for getter/collection/lookup reads and 216 B per add/remove pair. Compare only identical operations on identical machine/runtime settings; a single timing sample is not a speed ranking or a Microsoft WPF performance comparison. Hook-specific changes in a combined runtime require separate interpretation from this getter-only ABI correction.
