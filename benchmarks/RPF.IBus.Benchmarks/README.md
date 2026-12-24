# RPF.IBus.Benchmarks

This measures one key press through the Linux IBus input method client in `RPF.Platform.Linux`. A fake IBus service answers on a private D-Bus message bus.

## Run it

Linux only. It needs `dbus-daemon`.

```sh
dotnet run --project benchmarks/RPF.IBus.Benchmarks -c Release -f net11.0 -- --filter "*" --inProcess
```

The project targets `net10.0` and `net11.0`. For a profiler loop, pass `--trace <typed|composing> <count>`.

## What to look for

A regression is more time or allocated bytes per key.

See [measure performance](../../docs/contribute/measure-performance.md).
