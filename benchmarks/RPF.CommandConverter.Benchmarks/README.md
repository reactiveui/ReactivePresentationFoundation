# RPF.CommandConverter.Benchmarks

This measures `CommandConverter`, which turns a command name in XAML into a command object. It also measures registering the same XAML namespace list again.

## Run it

```sh
dotnet run --project benchmarks/RPF.CommandConverter.Benchmarks -c Release -f net11.0 -- --filter "*" --inProcess
```

The project targets `net10.0` and `net11.0`.

## What to look for

A regression is more time or bytes per conversion. A standard command name without an owner type should allocate nothing.

See [measure performance](../../docs/contribute/measure-performance.md).
