# ResourceValueHooks.Measurements

This measures resource lookup in `ResourceDictionary`, including dictionaries that override how a value is returned.

## Run it

This project is a library compiled against Microsoft's WPF reference declarations (`net10.0-windows`). It does not run by itself.

```sh
dotnet build benchmarks/ResourceValueHooks.Measurements/ResourceValueHooks.Measurements.csproj -c Release
```

To run it, call `ResourceValueHooks.Measurements.PublicCalls.Ordinary` or `.Hooks` from a host that loads WPF-compiled code on RPF with `WpfCompatibilityHost`. The repository does not include a ready-made host for this library.

## What to look for

A regression is more bytes or ticks per lookup, or a `Hooks` run where the override is no longer called.

See [measure performance](../../docs/contribute/measure-performance.md).
