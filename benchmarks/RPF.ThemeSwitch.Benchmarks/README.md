# Theme switch benchmark

`ThemeSwitchBenchmarks` switches `Application.ThemeMode` between Light and Dark for a measured tree of 10, 1,000 or 5,000 elements, with plain borders or with a button (template applied) for every fifth element. Run it from the repository root:

```bash
dotnet build benchmarks/RPF.ThemeSwitch.Benchmarks -c Release -m:1
dotnet benchmarks/RPF.ThemeSwitch.Benchmarks/bin/Release/net11.0/RPF.ThemeSwitch.Benchmarks.dll --filter '*ThemeSwitchBenchmarks*' --inProcess --warmupCount 5 --iterationCount 15
```

It is a separate project because it needs only the framework and Fluent assemblies, not a platform backend. Results are in [resource change propagation](../../docs/resource-change-propagation.md).
