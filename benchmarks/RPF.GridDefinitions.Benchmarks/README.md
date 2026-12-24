# RPF.GridDefinitions.Benchmarks

This measures the row and column definition collections of `Grid`: adding, inserting, finding, listing and laying out, with 4 and 32 columns.

## Run it

```sh
dotnet run --project benchmarks/RPF.GridDefinitions.Benchmarks -c Release -f net11.0 -- --filter "*" --inProcess
```

The project targets `net10.0` and `net11.0`. For a profiler loop, pass `--trace <count>`, and add a case name to run one case.

## What to look for

A regression is more time or bytes per operation, or `IndexOfEach` growing much faster than the number of columns.

See [measure performance](../../docs/contribute/measure-performance.md).
