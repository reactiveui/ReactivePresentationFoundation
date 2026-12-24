# RPF.EnumRegistration.Benchmarks

This compares two ways to register an enum type at startup, over 64 enums: a `TypeDescriptor` converter and a typed table of values (`RuntimeEnumRegistration`).

## Run it

```sh
dotnet run --project benchmarks/RPF.EnumRegistration.Benchmarks -c Release -f net11.0 -- --filter "*" --inProcess
dotnet run --project benchmarks/RPF.EnumRegistration.Benchmarks -c Release -f net11.0 -- cold series 60
```

The first command times repeated registration. The second starts a new process for each sample and times the first registration. The project targets `net10.0` and `net11.0`.

## What to look for

A regression is more time for the typed table, or the typed table losing its lead over the converter.

See [measure performance](../../docs/contribute/measure-performance.md).
