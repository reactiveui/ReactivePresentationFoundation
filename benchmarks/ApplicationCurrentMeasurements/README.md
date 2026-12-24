# ApplicationCurrentMeasurements

This measures the time and memory of creating one `Application` and then reading `Application.Current` many times. It exercises `Application` and `PresentationRuntime.ActivateApplication` in `RPF.PresentationFramework`.

## Run it

This is a plain console program, not a BenchmarkDotNet project. It targets `net10.0` only. It takes a label, the source checkout that it runs against, and a new output file.

```sh
dotnet run --project benchmarks/ApplicationCurrentMeasurements -c Release -f net10.0 -- current /absolute/path/to/rpf /absolute/path/to/result.json
```

The output file must not exist yet. Set `-p:RpfSourceRoot=/absolute/path/to/rpf` to build against another checkout.

## What to look for

A regression is more elapsed time for the same step, or more allocated bytes in the repeated reads. Run several fresh processes, because one run is noisy.

See [measure performance](../../docs/contribute/measure-performance.md).
