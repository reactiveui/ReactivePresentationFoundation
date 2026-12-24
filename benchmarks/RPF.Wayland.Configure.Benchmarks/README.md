# RPF.Wayland.Configure.Benchmarks

This measures how the Linux Wayland window code handles size messages from the compositor (the program that draws the desktop), restores window size and commits subsurface frames. A scripted compositor from the tests stands in for a real one.

## Run it

```sh
dotnet run --project benchmarks/RPF.Wayland.Configure.Benchmarks -c Release -f net11.0 -- --filter "*" --inProcess
```

The project targets `net10.0` and `net11.0`. For a profiler loop, pass `--trace <surface|proposal>`.

## What to look for

A regression is more time or bytes per batch. The times include the socket traffic and the scripted compositor.

See [measure performance](../../docs/contribute/measure-performance.md).
