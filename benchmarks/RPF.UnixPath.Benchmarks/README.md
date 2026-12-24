# RPF.UnixPath.Benchmarks

This measures resolving Unix file paths that contain `..` parts, including the file system checks.

## Run it

```sh
dotnet run --project benchmarks/RPF.UnixPath.Benchmarks -c Release -f net11.0 -- --filter "*" --inProcess
```

The project targets `net10.0` and `net11.0`. Run it on macOS to include the extra macOS checks.

## What to look for

A regression is more time or bytes per path, or a cost that grows faster than the number of `..` parts.

See [measure performance](../../docs/contribute/measure-performance.md).
