# RPF.ThemeSwitch.Benchmarks

This measures switching `Application.ThemeMode` between light and dark for trees of up to 5,000 elements with the Fluent theme.

`XamlSaveBenchmarks` measures `XamlServices.Save` for a panel and for a reference to a system color.

## Run it

```sh
dotnet run --project benchmarks/RPF.ThemeSwitch.Benchmarks -c Release -f net11.0 -- --filter "*ThemeSwitchBenchmarks*" --inProcess
```

The project targets `net10.0` and `net11.0`. A process allows one `Application`, so run one parameter combination of `ThemeModeKeyFilterBenchmarks` in each process.

## What to look for

A regression is more time or bytes per switch at the same number of elements.
