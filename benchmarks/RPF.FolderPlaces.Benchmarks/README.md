# RPF.FolderPlaces.Benchmarks

This measures how the Linux GTK folder dialog checks and resolves custom places (extra folders that an application adds to the dialog). It does not open a real dialog.

## Run it

```sh
RPF_BENCHMARK_PARENT_EXPECTATION=ordered RPF_BENCHMARK_DRIVE_EXPECTATION=rooted-length dotnet run --project benchmarks/RPF.FolderPlaces.Benchmarks -c Release -f net11.0 -p:PublishAot=false -p:IsAotCompatible=false -- --filter "*" --inProcess
```

The project targets `net10.0` and `net11.0`. The two variables tell the setup which behavior to expect, so that the drive and parent benchmarks can check they loaded the right code.

For a profiler loop, pass `--trace <mode>`, for example `open` or `closed`. To write an allocation count to a file, pass `--allocation <mode> <file>`. `TraceWorkload.cs` lists the modes.

## What to look for

A regression is more time or bytes per check for the same input.

See [measure performance](../../docs/contribute/measure-performance.md).
