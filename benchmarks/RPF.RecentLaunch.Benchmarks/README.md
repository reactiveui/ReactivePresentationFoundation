# RPF.RecentLaunch.Benchmarks

This measures building the command that reopens an application from the Linux GTK recent files list, for short and very long arguments. It does not launch anything.

## Run it

```sh
dotnet run --project benchmarks/RPF.RecentLaunch.Benchmarks -c Release -f net11.0 -- --filter "*" --inProcess
```

The project targets `net10.0` and `net11.0`. For a profiler loop, pass `--trace <scenario> <count>`.

## What to look for

A regression is more time or bytes per command, or a cost that grows faster than the argument length.

See [measure performance](../../docs/contribute/measure-performance.md).
