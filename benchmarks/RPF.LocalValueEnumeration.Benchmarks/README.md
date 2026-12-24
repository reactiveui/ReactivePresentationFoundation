# RPF.LocalValueEnumeration.Benchmarks

This measures `GetLocalValueEnumerator`, which lists the values set directly on an object. It times taking the list, reading it, and both together.

## Run it

This is a plain console program that targets `net10.0`. It takes no arguments and prints CSV.

```sh
dotnet run --project benchmarks/RPF.LocalValueEnumeration.Benchmarks -c Release -f net10.0
```

## What to look for

A regression is more time or bytes per operation, or allocations when reading a list that was already taken. Values from styles must not add cost.

See [measure performance](../../docs/contribute/measure-performance.md).
