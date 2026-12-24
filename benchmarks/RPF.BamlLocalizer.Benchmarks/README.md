# RPF.BamlLocalizer.Benchmarks

This measures `BamlLocalizer.UpdateBaml`, which rewrites compiled XAML (BAML) with translated values. Cases use documents of 10 and 200 buttons with several kinds of changed value.

## Run it

```sh
dotnet run --project benchmarks/RPF.BamlLocalizer.Benchmarks -c Release -f net11.0 -- --filter "*" --inProcess
```

The project targets `net10.0` and `net11.0`.

## What to look for

A regression is more time or more allocated memory per update, most of all in `UpdateUnchanged`, which only copies records.

See [measure performance](../../docs/contribute/measure-performance.md).
