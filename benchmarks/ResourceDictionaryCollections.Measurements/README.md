# ResourceDictionaryCollections.Measurements

This measures reading and changing `ResourceDictionary.MergedDictionaries`, and looking up resources through merged dictionaries.

## Run it

This project is a library compiled against Microsoft's WPF reference assemblies (`net10.0-windows`). It does not run by itself.

```sh
dotnet build benchmarks/ResourceDictionaryCollections.Measurements/ResourceDictionaryCollections.Measurements.csproj -c Release
```

To run it, call `ResourceDictionaryCollections.Measurements.PublicCalls.Ordinary` from a host that loads WPF-compiled code on RPF with `WpfCompatibilityHost`. The repository does not include a ready-made host for this library.

## What to look for

A regression is more bytes or ticks for the same collection read, lookup, or add and remove pair.

See [measure performance](../../docs/contribute/measure-performance.md).
