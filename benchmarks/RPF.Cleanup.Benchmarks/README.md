# RPF.Cleanup.Benchmarks

This measures a preview run of the repository cleanup tool over a generated Git repository of 128 or 2,048 files.

## Run it

Build the cleanup tool in Release. Set `RPF_CLEANUP_BENCH_DLL` to its DLL, then run the benchmark.

```sh
RPF_CLEANUP_BENCH_DLL=/absolute/path/to/cleanup.dll dotnet run --project benchmarks/RPF.Cleanup.Benchmarks -c Release -f net11.0 -- --filter "*" --inProcess
```

The project targets `net10.0` and `net11.0`. It creates test repositories in the temporary folder and does not delete them.

## What to look for

A regression is more time per preview for the same number of files.

See [measure performance](../../docs/contribute/measure-performance.md).
