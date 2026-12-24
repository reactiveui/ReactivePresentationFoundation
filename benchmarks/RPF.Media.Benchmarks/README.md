# RPF.Media.Benchmarks

This measures how `RPF.Media` accepts a media source address before playback starts, for file and HTTPS addresses. It does not connect or decode.

## Run it

```sh
dotnet run --project benchmarks/RPF.Media.Benchmarks -c Release -f net11.0 -- --filter "*" --inProcess
```

The project targets `net10.0` and `net11.0`. Pass `--trace` to run a profiler loop.

## What to look for

A regression is more time or allocated bytes per open request.

See [measure performance](../../docs/contribute/measure-performance.md).
