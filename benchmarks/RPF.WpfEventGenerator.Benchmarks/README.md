# RPF.WpfEventGenerator.Benchmarks

This measures the build step `RPFGenerateWpfEventApi`, which generates the WPF event code. It compares a baseline copy of `Directory.Build.targets` with your working copy.

## Run it

First make the two snapshots in a folder outside the repository (PowerShell). Then set `RPF_GENERATOR_BENCHMARK_ROOT` and run.

```sh
pwsh benchmarks/RPF.WpfEventGenerator.Benchmarks/Prepare-Snapshots.ps1 -ScratchRoot /absolute/scratch -BaselineRevision HEAD
RPF_GENERATOR_BENCHMARK_ROOT=/absolute/scratch dotnet run --project benchmarks/RPF.WpfEventGenerator.Benchmarks -c Release -f net11.0 -- --filter "*" --unrollFactor 1
```

The project targets `net10.0` and `net11.0`. Instead of the filter, `--alternating <owner> <count>` times the two copies in turn.

## What to look for

A regression is a working copy that takes clearly longer than the baseline, or generated code that differs.

See [measure performance](../../docs/contribute/measure-performance.md).
