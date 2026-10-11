# IBus key benchmarks

`IBusKeyBenchmarks.Key` measures the per-key path of the Linux IBus client: `IBusTextInput.TryFilter` sends the key with
`ProcessKeyEvent`, the answer comes back over D-Bus, and `ReleaseKeys` and `TryDequeue` give the window the key or the
notifications. The daemon is the in-process fake of the tests (`FakeIBusDaemon`) on a private `dbus-daemon`, so every key
includes one method call routed through the bus daemon (four socket transfers). `Composing` selects an engine that uses the key and
sends a preedit text before its answer (`true`) or one that leaves the key to the window (`false`).

Linux only: it needs `dbus-daemon`. Build each target framework on its own, because the repository sets `TargetFramework`:

```bash
dotnet build benchmarks/RPF.IBus.Benchmarks/RPF.IBus.Benchmarks.csproj -c Release -f net10.0
dotnet build benchmarks/RPF.IBus.Benchmarks/RPF.IBus.Benchmarks.csproj -c Release -f net11.0
dotnet benchmarks/RPF.IBus.Benchmarks/bin/Release/net11.0/RPF.IBus.Benchmarks.dll --inProcess --filter '*IBusKeyBenchmarks*'
```

For an EventPipe allocation trace, `--trace typed <count>` or `--trace composing <count>` runs the setup and then the given
number of keys without BenchmarkDotNet:

```bash
dotnet-trace collect --profile gc-verbose -o <scratch>/typed.nettrace -- \
  dotnet benchmarks/RPF.IBus.Benchmarks/bin/Release/net11.0/RPF.IBus.Benchmarks.dll --trace typed 20000
```

## Results

18 December 2026, Linux x64 (Ubuntu 24.04.5, Intel Xeon 2.10 GHz, 4 cores), SDK 11.0.101, BenchmarkDotNet 0.15.8, in-process.

| Runtime | Composing | Mean | Error | StdDev |
|---|---|---:|---:|---:|
| .NET 10.0.16 | false | 112.7 us | 4.13 us | 12.00 us |
| .NET 10.0.16 | true | 119.1 us | 4.42 us | 12.95 us |
| .NET 11.0.1 | false | 136.5 us | 4.66 us | 13.51 us |
| .NET 11.0.1 | true | 154.6 us | 5.58 us | 16.35 us |

There is no baseline: the code before this change had no IBus path. The time is mostly the socket round trips.

GcVerbose traces of 20000 keys, less a setup-only trace: about 1.3 KB of sampled allocation per key in the whole process, which
includes the fake daemon and both D-Bus connections. The allocations at RPF call sites are the two async state machines of
Tmds.DBus.Protocol `CallMethodAsync` started by `IBusInputContext.ProcessKeyEvent` (about 340 bytes per key), and in the composing
case the preedit strings of `IBusText.Read`. The rest is the Tmds.DBus receive loop (socket reads, message paths) and the fake
daemon. `IBusEventQueue` and `IBusTextInput` had no sampled allocations.

Verified on Linux. Not verified on Windows or macOS.
