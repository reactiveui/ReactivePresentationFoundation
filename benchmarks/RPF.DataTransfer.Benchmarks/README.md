# RPF.DataTransfer.Benchmarks

This measures turning clipboard and drag and drop data in a `DataObject` into bytes, and reading it back with `TryGetData<T>`. It uses 16 and 1,024 integers, both typed and as JSON.

## Run it

```sh
dotnet run --project benchmarks/RPF.DataTransfer.Benchmarks -c Release -f net11.0 -- --filter "*" --inProcess
```

The project targets `net10.0` and `net11.0`. For a profiler loop, pass `--trace <set-typed|get-typed|set-json|get-json> <operations>`.

## What to look for

A regression is more time or allocated bytes per copy or read at the same item count.

See [measure performance](../../docs/contribute/measure-performance.md).
