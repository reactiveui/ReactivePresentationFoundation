# Resource value hook measurements

This standalone C# library builds against Microsoft WPF reference declarations with `dotnet build -c Release`. It contains no Microsoft implementation code. Stage the DLL beside an independently frozen RPF runtime and the existing `DecoratorRecovery.PortableHost`, then invoke `ResourceValueHooks.Measurements.PublicCalls.Ordinary` or `.Hooks` through that host. Preserve the exact actor and source hashes between old/new runs.

Both entries perform a fixed 128-operation warmup followed by 16,384 ordinary operations or 4,096 hook operations. Thread allocation uses `GC.GetAllocatedBytesForCurrentThread`; elapsed time uses Stopwatch timestamp/frequency. Delegates and collection setup happen before measurement. Reflection is used once during merged-collection setup to work around the separately recorded RPF/WPF return-type ABI mismatch; no reflection occurs inside measured loops. `GC.KeepAlive` consumes every result.

`Hooks` checks actual override substitution first and reports unsupported with marker 1 on the old runtime. This is not a zero-allocation baseline for absent behavior. Successful entries return marker 31. The host independently verifies the actual loaded private RPF framework, actor identity and failures.

The observer project intentionally uses a standalone package/analyzer policy like the existing generated-page observer, while production and unit-test changes retain the repository's strict analyzer policy. First setup ABI failure and preliminary analyzer failures are preserved in ignored evidence rather than deleted.
