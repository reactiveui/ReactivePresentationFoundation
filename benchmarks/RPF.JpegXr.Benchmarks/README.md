# JPEG XR decode and encode benchmarks

`JpegXrDecodeBenchmarks.Decode` decodes a JPEG XR file through `BitmapSource.Decode(ReadOnlySpan<byte>)`, the managed port of
the jxrlib decoder (see [JPEG XR decoding](../../docs/jpeg-xr-decoding.md)), and copies the pixels into a buffer the benchmark
owns. No image host is involved. `Image` selects the input:

| Image | Size | Encoding |
|---|---|---|
| `small-lossless` | 64 x 48, 24bppBGR | quality 1 (lossless), overlap 1, 4:4:4 |
| `small-lossy` | 64 x 48, 24bppBGR | quality 30, overlap 1, 4:4:4 |
| `large-lossless` | 1024 x 768, 24bppBGR | quality 1 (lossless), overlap 1, 4:4:4 |
| `large-lossy` | 1024 x 768, 24bppBGR | quality 30, overlap 1, 4:4:4 |

The files are not in the repository. They hold the synthetic pattern of `tests/RPF.Media.Tests/Fixtures/JpegXr/PROVENANCE.txt`
(sine and cosine bands over a disc, seeded noise of amplitude 0.05), encoded with a small C program linked against jxrlib
(https://github.com/4creators/jxrlib) with frequency ordering, one tile and no alpha. Put the four files, named as above with the
extension `.jxr`, in a folder and set `RPF_JPEGXR_BENCH_DIR` to it. Build each target framework and run in process:

```bash
dotnet build benchmarks/RPF.JpegXr.Benchmarks/RPF.JpegXr.Benchmarks.csproj -c Release
RPF_JPEGXR_BENCH_DIR=<folder> dotnet benchmarks/RPF.JpegXr.Benchmarks/bin/Release/net11.0/RPF.JpegXr.Benchmarks.dll \
  --filter '*' --inProcess --warmupCount 5 --iterationCount 20
```

## Results

18 December 2026, Linux x64 (Ubuntu 24.04.5, Intel Xeon 2.10 GHz, 4 cores), SDK 11.0.101, BenchmarkDotNet 0.15.8, in process,
5 warmups and 20 iterations. Mean ± the 99.9% half interval (Error) and the standard deviation.

| Image | net10.0 (10.0.16) | StdDev | net11.0 (11.0.1) | StdDev |
|---|---:|---:|---:|---:|
| `small-lossless` | 218.1 ± 21.23 us | 24.45 us | 224.1 ± 17.55 us | 20.21 us |
| `small-lossy` | 157.0 ± 6.42 us | 7.13 us | 144.9 ± 11.81 us | 13.61 us |
| `large-lossless` | 58,577.6 ± 4,530.80 us | 5,217.67 us | 66,038.6 ± 1,993.23 us | 2,295.40 us |
| `large-lossy` | 43,674.9 ± 2,195.16 us | 2,527.95 us | 44,092.4 ± 3,024.21 us | 3,482.68 us |

There is no baseline: before the port RPF had no JPEG XR decoder, and the same call threw. The runtimes overlap for every case
except `large-lossless`, where net11.0 was slower in this run; that difference is not explained and was not repeated.
BenchmarkDotNet reported a multimodal distribution for net10.0.

## Profiles

A sampled CPU profile (EventPipe `dotnet-sampled-thread-time`, net11.0, all four images, samples under `Decode`) gave 25,036
samples under `JpegXrDecoder.ToBitmapSource`: `JpegXrCodestream.Decode` 22,424 inclusive and 8,665 self (the bit reading and
macroblock loop inlined into it), `JpegXrPlane.DecodePlaneCoefficients` 7,631 inclusive (the adaptive Huffman run and level
decoding of the highpass band), `JpegXrInverseTransform.TransformMacroblock` 2,066, `JpegXrPixelWriter.WriteRow` 2,074 inclusive,
and the bitmap creation after the decode (`BitmapSource.Create`, `RawBitmapConversion.ToBgraBasic`, `CachedBitmap` copy and
`Freezable.RaiseGraphChanged`) about 1,000.

`GcVerbose` traces on net10.0 and net11.0 (all four images, stacks under `Decode`) sampled these allocations per call site, in
order of weight: the pixel array of the decoded bitmap (`JpegXrDecoder.ToBitmapSource`), the two macroblock rows of each channel
of a plane (`int[]`, `JpegXrPlane` constructor; about 410 KB for a 1024 pixel wide 4:4:4 image), the BGRA copy that every
RPF bitmap snapshot keeps for rendering (`RawBitmapConversion.ToBgraBasic`), the `List<Freezable>` of `Freezable.RaiseGraphChanged`
when the bitmap is frozen, the copies made by `BitmapSource.Create` and `CachedBitmap.FromRawSnapshot`, the copy of the encoded
bytes in `BitmapSource.Decode`, and small per-image objects (coding contexts, quantizers, bit reader, tile tables). The sampled
weights are not exact bytes per call. Nothing was sampled per macroblock or per pixel: every allocation is per image, and its
size follows the image width (rows) or the image size (pixels). The pixel buffer and the bitmap are part of the result; the
plane rows, the double copy of the pixels and the copy of the encoded bytes could be pooled or avoided.

## Encode

`JpegXrEncodeBenchmarks.Encode` creates a `WmpBitmapEncoder` (with `Lossless` set from the parameter, other options at their WPF
defaults, so the lossy case uses `ImageQualityLevel` 0.9), adds `BitmapFrame.Create` of a frozen BGR24 source and saves to
`Stream.Null`. The source has a synthetic pattern, 64 x 48 (`small`) or 1024 x 768 (`large`). No input files are needed:

```bash
dotnet build benchmarks/RPF.JpegXr.Benchmarks/RPF.JpegXr.Benchmarks.csproj -c Release
dotnet benchmarks/RPF.JpegXr.Benchmarks/bin/Release/net11.0/RPF.JpegXr.Benchmarks.dll \
  --filter '*JpegXrEncodeBenchmarks*' --inProcess --warmupCount 5 --iterationCount 20
```

19 December 2026, the same machine and settings as the decode results. Mean ± the 99.9% half interval (Error) and the standard
deviation.

| Size | Lossless | net10.0 (10.0.16) | StdDev | net11.0 (11.0.1) | StdDev |
|---|---|---:|---:|---:|---:|
| `small` | `False` | 376.5 ± 2.28 us | 2.54 us | 371.7 ± 3.46 us | 3.98 us |
| `small` | `True` | 431.0 ± 6.36 us | 7.33 us | 423.5 ± 1.99 us | 2.21 us |
| `large` | `False` | 105,446.7 ± 3,431.56 us | 3,951.79 us | 105,213.8 ± 2,612.27 us | 3,008.29 us |
| `large` | `True` | 108,076.8 ± 3,086.95 us | 3,554.94 us | 105,031.6 ± 2,518.67 us | 2,799.50 us |

There is no baseline: before the port `WmpBitmapEncoder.Save` threw `NotSupportedException`. The error intervals of the two runtimes overlap
in every case.

`GcVerbose` traces on net10.0 and net11.0 (all four cases, 3 warmups and 8 iterations, stacks under `Encode`) attribute about 96%
of the sampled bytes to the bitmap snapshot of the new frame, built by `BitmapFrame.Create` and completed on the first pixel read
(inside `Save`, through `EncoderFrame.FromNative`) (`BitmapFrame.Create`,
`SourceBitmapFrame.EnsureImageCreated`, `BitmapSource.CopySnapshot`, `BitmapSource.EnsureDpiCreated`: several copies of the
source pixels; `Freezable.RaiseGraphChanged`: `List<Freezable>`), which is shared imaging code outside the encoder. The encoder's
own sampled allocations, in order of weight, are the converted copy of the frame pixels (`EncoderFrame.FromNative`), the container
file (`JpegXrEncoder.WriteContainer`), the growth of the pooled codestream buffers (`JpegXrBitWriter.Ensure`, rented from
`ArrayPool<byte>.Shared`), the macroblock rows of the planes (`int[]`, `JpegXrEncoderPlane` constructor) and the coding contexts
(`JpegXrAdaptiveHuffman`). Every one is per image; nothing was sampled per macroblock or per pixel. The pixel copy could be avoided
when the frame already has the stored format, and the codestream buffers could be sized from the image before encoding.

Verified on Linux. Not verified on Windows or macOS.
