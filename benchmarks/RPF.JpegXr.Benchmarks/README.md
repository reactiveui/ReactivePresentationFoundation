# RPF.JpegXr.Benchmarks

This measures the JPEG XR image codec: decoding, encoding, display loading, quarter-turn rotation, reading from a stream that cannot seek, and bitmap pixel copies.

## Run it

```sh
dotnet run --project benchmarks/RPF.JpegXr.Benchmarks -c Release -f net11.0 -- --filter "*JpegXrEncodeBenchmarks*" --inProcess
```

The project targets `net10.0` and `net11.0`. The decode and display benchmarks need input files that are not in the repository. Set `RPF_JPEGXR_BENCH_DIR` to a folder that holds `small-lossless.jxr`, `small-lossy.jxr`, `large-lossless.jxr` and `large-lossy.jxr`. The small images are 64 by 48 pixels and the large ones 1024 by 768, in 24 bit BGR.

## What to look for

A regression is more time or bytes per image, or a `FrameCreate` or `Clone` cost that grows with image size.

See [measure performance](../../docs/contribute/measure-performance.md).
