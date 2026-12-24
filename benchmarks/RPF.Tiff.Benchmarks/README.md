# RPF.Tiff.Benchmarks

This measures the managed TIFF image codec: decoding, encoding with several compression types, and reading metadata.

## Run it

```sh
dotnet run --project benchmarks/RPF.Tiff.Benchmarks -c Release -f net11.0 -- --filter "*TiffEncodeBenchmarks*" --inProcess
```

The project targets `net10.0` and `net11.0`. Decode inputs are not in the repository. Set `RPF_TIFF_BENCH_DIR` to a folder that holds the files named in `TiffDecodeBenchmarks.cs`, such as `rgb8-lzw.tiff` and `bilevel-g4.tiff`.

For a profiler loop, pass `--trace <image> <count>` or `--trace-metadata <side> <count>`.

## What to look for

A regression is more time or bytes per image for the same input and compression.

See [measure performance](../../docs/contribute/measure-performance.md).
